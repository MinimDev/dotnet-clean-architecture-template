using System.Linq.Expressions;
using CleanArchitecture.Application.Common.Interfaces;
using CleanArchitecture.Application.Features.AppSettings.Commands.UpdateAppSetting;
using CleanArchitecture.Domain.Entities;
using Moq;
using Shouldly;

namespace CleanArchitecture.Application.UnitTests.Features.AppSettings;

public class UpdateAppSettingCommandHandlerTests
{
    private readonly Mock<IUnitOfWork> _uowMock = new();
    private readonly Mock<IRepository<AppSetting>> _repoMock = new();
    private readonly UpdateAppSettingCommandHandler _handler;

    public UpdateAppSettingCommandHandlerTests()
    {
        _uowMock.Setup(u => u.Repository<AppSetting>()).Returns(_repoMock.Object);
        _handler = new UpdateAppSettingCommandHandler(_uowMock.Object);
    }

    [Fact]
    public async Task Handle_WhenSettingExistsAndValid_UpdatesAndSavesViaUnitOfWork()
    {
        var setting = AppSetting.Create("Features.EnableBeta", "false", "boolean");
        _repoMock.Setup(r => r.FindAsync(It.IsAny<Expression<Func<AppSetting, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([setting]);

        var result = await _handler.Handle(new UpdateAppSettingCommand("Features.EnableBeta", "true"), CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        setting.Value.ShouldBe("true");
        _repoMock.Verify(r => r.Update(setting), Times.Once);
        _uowMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenSettingIsReadOnly_ReturnsFailureWithoutSaving()
    {
        var setting = AppSetting.Create("System.Version", "1.10.0", "string", isReadOnly: true);
        _repoMock.Setup(r => r.FindAsync(It.IsAny<Expression<Func<AppSetting, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([setting]);

        var result = await _handler.Handle(new UpdateAppSettingCommand("System.Version", "2.0.0"), CancellationToken.None);

        result.IsSuccess.ShouldBeFalse();
        result.Error.ShouldNotBeNull();
        result.Error!.ShouldContain("read-only");
        _uowMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenBooleanValueInvalid_ReturnsFailureWithoutSaving()
    {
        var setting = AppSetting.Create("Features.EnableBeta", "false", "boolean");
        _repoMock.Setup(r => r.FindAsync(It.IsAny<Expression<Func<AppSetting, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([setting]);

        var result = await _handler.Handle(new UpdateAppSettingCommand("Features.EnableBeta", "not-a-bool"), CancellationToken.None);

        result.IsSuccess.ShouldBeFalse();
        _uowMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
