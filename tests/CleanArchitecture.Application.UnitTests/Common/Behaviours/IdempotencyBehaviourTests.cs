using System.Text.Json;
using CleanArchitecture.Application.Common.Behaviours;
using CleanArchitecture.Application.Common.Exceptions;
using CleanArchitecture.Application.Common.Interfaces;
using CleanArchitecture.Application.Common.Models;
using Mediator;
using Microsoft.Extensions.Logging;
using Moq;
using Shouldly;

namespace CleanArchitecture.Application.UnitTests.Common.Behaviours;

public class IdempotencyBehaviourTests
{
    private readonly Mock<IIdempotencyService> _idempotencyServiceMock;
    private readonly Mock<IIdempotencyKeyAccessor> _keyAccessorMock;
    private readonly Mock<ICurrentUserService> _currentUserMock;
    private readonly Mock<ILogger<IdempotencyBehaviour<TestCommand, Result<Guid>>>> _loggerMock;
    private readonly IdempotencyBehaviour<TestCommand, Result<Guid>> _behaviour;

    public IdempotencyBehaviourTests()
    {
        _idempotencyServiceMock = new Mock<IIdempotencyService>();
        _keyAccessorMock = new Mock<IIdempotencyKeyAccessor>();
        _currentUserMock = new Mock<ICurrentUserService>();
        _loggerMock = new Mock<ILogger<IdempotencyBehaviour<TestCommand, Result<Guid>>>>();

        _currentUserMock.Setup(u => u.UserId).Returns("user-a");

        _behaviour = new IdempotencyBehaviour<TestCommand, Result<Guid>>(
            _idempotencyServiceMock.Object,
            _keyAccessorMock.Object,
            _currentUserMock.Object,
            _loggerMock.Object);
    }

    private static string ExpectedScopedKey(string userId, string rawKey) =>
        $"{userId}:{typeof(TestCommand).FullName}:{rawKey}";

    [Fact]
    public async Task Handle_WithoutIdempotencyKey_CallsNextDirectlyWithoutTouchingCache()
    {
        _keyAccessorMock.Setup(k => k.GetIdempotencyKey()).Returns((string?)null);

        var expectedResult = Result<Guid>.Success(Guid.NewGuid());
        var nextCalled = false;
        MessageHandlerDelegate<TestCommand, Result<Guid>> next = (msg, ct) =>
        {
            nextCalled = true;
            return ValueTask.FromResult(expectedResult);
        };

        var result = await _behaviour.Handle(new TestCommand("Item 1"), next, CancellationToken.None);

        nextCalled.ShouldBeTrue();
        result.Data.ShouldBe(expectedResult.Data);
        _idempotencyServiceMock.Verify(s => s.GetCachedResponseAsync(It.IsAny<string>()), Times.Never);
        _idempotencyServiceMock.Verify(
            s => s.CacheResponseAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<string?>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_WithUncachedKey_ExecutesHandlerAndCachesScopedResultWithHash()
    {
        const string key = "test-key-123";
        var scopedKey = ExpectedScopedKey("user-a", key);
        _keyAccessorMock.Setup(k => k.GetIdempotencyKey()).Returns(key);
        _idempotencyServiceMock.Setup(s => s.GetCachedResponseAsync(scopedKey))
            .ReturnsAsync((IdempotencyResult?)null);

        var expectedResult = Result<Guid>.Success(Guid.NewGuid());
        MessageHandlerDelegate<TestCommand, Result<Guid>> next = (msg, ct) => ValueTask.FromResult(expectedResult);

        var result = await _behaviour.Handle(new TestCommand("Item 1"), next, CancellationToken.None);

        result.Data.ShouldBe(expectedResult.Data);
        _idempotencyServiceMock.Verify(s => s.AcquireLockAsync(scopedKey, It.IsAny<CancellationToken>()), Times.Once);
        _idempotencyServiceMock.Verify(s => s.GetCachedResponseAsync(scopedKey), Times.Once);
        _idempotencyServiceMock.Verify(s => s.CacheResponseAsync(
            scopedKey,
            It.Is<string>(json => json.Contains(expectedResult.Data.ToString())),
            It.IsAny<TimeSpan>(),
            It.Is<string?>(hash => !string.IsNullOrEmpty(hash))), Times.Once);
    }

    [Fact]
    public async Task Handle_WithCachedKeyAndSamePayload_ReturnsCachedResponseWithoutCallingNext()
    {
        const string key = "cached-key-456";
        var scopedKey = ExpectedScopedKey("user-a", key);
        var command = new TestCommand("Item 1");
        var cachedGuid = Guid.NewGuid();
        var serialized = JsonSerializer.Serialize(Result<Guid>.Success(cachedGuid));

        _keyAccessorMock.Setup(k => k.GetIdempotencyKey()).Returns(key);
        _idempotencyServiceMock.Setup(s => s.GetCachedResponseAsync(scopedKey))
            .ReturnsAsync(new IdempotencyResult(serialized, DateTime.UtcNow.AddMinutes(-5)));

        var nextCalled = false;
        MessageHandlerDelegate<TestCommand, Result<Guid>> next = (msg, ct) =>
        {
            nextCalled = true;
            return ValueTask.FromResult(Result<Guid>.Failure("Should not be called"));
        };

        var result = await _behaviour.Handle(command, next, CancellationToken.None);

        nextCalled.ShouldBeFalse();
        result.IsSuccess.ShouldBeTrue();
        result.Data.ShouldBe(cachedGuid);
    }

    [Fact]
    public async Task Handle_SameKeyDifferentUser_DoesNotReturnFirstUsersCachedResponse()
    {
        const string sharedKey = "same-client-guid";
        var userAScopedKey = ExpectedScopedKey("user-a", sharedKey);
        var userBScopedKey = ExpectedScopedKey("user-b", sharedKey);

        var userAResponse = JsonSerializer.Serialize(Result<Guid>.Success(Guid.NewGuid()));
        _keyAccessorMock.Setup(k => k.GetIdempotencyKey()).Returns(sharedKey);
        _idempotencyServiceMock.Setup(s => s.GetCachedResponseAsync(userAScopedKey))
            .ReturnsAsync(new IdempotencyResult(userAResponse, DateTime.UtcNow));
        _idempotencyServiceMock.Setup(s => s.GetCachedResponseAsync(userBScopedKey))
            .ReturnsAsync((IdempotencyResult?)null);

        // Switch active user to user-b
        _currentUserMock.Setup(u => u.UserId).Returns("user-b");

        var userBGuid = Guid.NewGuid();
        var nextCalledForUserB = false;
        MessageHandlerDelegate<TestCommand, Result<Guid>> next = (msg, ct) =>
        {
            nextCalledForUserB = true;
            return ValueTask.FromResult(Result<Guid>.Success(userBGuid));
        };

        var result = await _behaviour.Handle(new TestCommand("Item 1"), next, CancellationToken.None);

        nextCalledForUserB.ShouldBeTrue();
        result.Data.ShouldBe(userBGuid);
    }

    [Fact]
    public async Task Handle_SameKeyAndUserWithDifferentPayload_ThrowsIdempotencyConflictException()
    {
        const string key = "reuse-key-789";
        var scopedKey = ExpectedScopedKey("user-a", key);
        var serialized = JsonSerializer.Serialize(Result<Guid>.Success(Guid.NewGuid()));

        _keyAccessorMock.Setup(k => k.GetIdempotencyKey()).Returns(key);
        _idempotencyServiceMock.Setup(s => s.GetCachedResponseAsync(scopedKey))
            .ReturnsAsync(new IdempotencyResult(serialized, DateTime.UtcNow, RequestHash: "DIFFERENT_PAYLOAD_HASH"));

        MessageHandlerDelegate<TestCommand, Result<Guid>> next = (msg, ct) =>
            ValueTask.FromResult(Result<Guid>.Success(Guid.NewGuid()));

        await Should.ThrowAsync<IdempotencyConflictException>(async () =>
            await _behaviour.Handle(new TestCommand("Tampered Payload"), next, CancellationToken.None));
    }

    public record TestCommand(string Name) : IRequest<Result<Guid>>;
}
