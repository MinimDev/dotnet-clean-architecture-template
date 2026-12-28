using System.Linq.Expressions;
using CleanArchitecture.Application.Common.Interfaces;
using CleanArchitecture.Application.Features.Notifications.Commands.MarkAllAsRead;
using CleanArchitecture.Application.Features.Notifications.Commands.MarkAsRead;
using CleanArchitecture.Domain.Entities;
using Moq;
using Shouldly;

namespace CleanArchitecture.Application.UnitTests.Features.Notifications;

public class NotificationCommandHandlersTests
{
    private readonly Mock<IUnitOfWork> _uowMock = new();
    private readonly Mock<IRepository<Notification>> _repoMock = new();
    private readonly Mock<ICurrentUserService> _currentUserMock = new();

    public NotificationCommandHandlersTests()
    {
        _uowMock.Setup(u => u.Repository<Notification>()).Returns(_repoMock.Object);
        _currentUserMock.Setup(u => u.UserId).Returns("user-1");
    }

    [Fact]
    public async Task MarkAsRead_WhenOwnedByCurrentUser_MarksReadAndSavesViaUnitOfWork()
    {
        var notification = Notification.Create("user-1", "Alert", "Hello");
        _repoMock.Setup(r => r.GetByIdAsync(notification.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(notification);

        var handler = new MarkNotificationAsReadCommandHandler(_uowMock.Object, _currentUserMock.Object);
        var result = await handler.Handle(new MarkNotificationAsReadCommand(notification.Id), CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        notification.IsRead.ShouldBeTrue();
        _repoMock.Verify(r => r.Update(notification), Times.Once);
        _uowMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task MarkAsRead_WhenOwnedByAnotherUser_ReturnsFailureWithoutSaving()
    {
        var notification = Notification.Create("other-user", "Private", "Secret");
        _repoMock.Setup(r => r.GetByIdAsync(notification.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(notification);

        var handler = new MarkNotificationAsReadCommandHandler(_uowMock.Object, _currentUserMock.Object);
        var result = await handler.Handle(new MarkNotificationAsReadCommand(notification.Id), CancellationToken.None);

        result.IsSuccess.ShouldBeFalse();
        notification.IsRead.ShouldBeFalse();
        _uowMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task MarkAllAsRead_MarksUnreadItemsAndSavesOnceViaUnitOfWork()
    {
        var n1 = Notification.Create("user-1", "N1", "M1");
        var n2 = Notification.Create(null, "Broadcast", "M2");
        _repoMock.Setup(r => r.FindAsync(It.IsAny<Expression<Func<Notification, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([n1, n2]);

        var handler = new MarkAllNotificationsAsReadCommandHandler(_uowMock.Object, _currentUserMock.Object);
        var result = await handler.Handle(new MarkAllNotificationsAsReadCommand(), CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        n1.IsRead.ShouldBeTrue();
        n2.IsRead.ShouldBeTrue();
        _repoMock.Verify(r => r.Update(It.IsAny<Notification>()), Times.Exactly(2));
        _uowMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
