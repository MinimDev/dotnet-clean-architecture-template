using CleanArchitecture.Application.Common.Behaviours;
using CleanArchitecture.Application.Common.Interfaces;
using CleanArchitecture.Application.Common.Models;
using CleanArchitecture.Domain.Common;
using CleanArchitecture.Domain.Entities;
using CleanArchitecture.Domain.Events;
using Mediator;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Shouldly;

namespace CleanArchitecture.Application.UnitTests.Common.Behaviours;

public class DomainEventPublishingBehaviourTests
{
    private sealed record TestWriteCommand : IMessage;

    [Fact]
    public async Task Handle_WhenDownstreamHandlerThrows_DoesNotPublishGhostDomainEvents()
    {
        var setting = AppSetting.Create("Feature.X", "true");
        var mockUow = new Mock<IUnitOfWork>();
        mockUow.Setup(u => u.GetAndClearDomainEvents())
            .Returns([new AppSettingChangedEvent(setting)]);

        var mockEventBus = new Mock<IEventBus>();

        var behaviour = new DomainEventPublishingBehaviour<TestWriteCommand, Result<Guid>>(
            NullLogger<DomainEventPublishingBehaviour<TestWriteCommand, Result<Guid>>>.Instance,
            mockUow.Object,
            mockEventBus.Object);

        await Should.ThrowAsync<InvalidOperationException>(async () =>
            await behaviour.Handle(
                new TestWriteCommand(),
                (_, _) => throw new InvalidOperationException("Simulated SQL constraint / connection failure"),
                CancellationToken.None));

        mockUow.Verify(u => u.GetAndClearDomainEvents(), Times.Never);
        mockEventBus.Verify(
            b => b.PublishAsync(It.IsAny<IDomainEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_WhenCommittedDomainEventsExist_PublishesAllEventsToEventBus()
    {
        var committedEvent = new AppSettingChangedEvent(AppSetting.Create("Feature.X", "true"));

        var mockUow = new Mock<IUnitOfWork>();
        mockUow.Setup(u => u.GetAndClearDomainEvents())
            .Returns([committedEvent]);

        var mockEventBus = new Mock<IEventBus>();

        var behaviour = new DomainEventPublishingBehaviour<TestWriteCommand, Result<bool>>(
            NullLogger<DomainEventPublishingBehaviour<TestWriteCommand, Result<bool>>>.Instance,
            mockUow.Object,
            mockEventBus.Object);

        var res = await behaviour.Handle(
            new TestWriteCommand(),
            (_, _) => ValueTask.FromResult(Result<bool>.Success(true)),
            CancellationToken.None);

        res.IsSuccess.ShouldBeTrue();
        mockEventBus.Verify(
            b => b.PublishAsync(
                It.Is<object>(e => ReferenceEquals(e, committedEvent)),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
