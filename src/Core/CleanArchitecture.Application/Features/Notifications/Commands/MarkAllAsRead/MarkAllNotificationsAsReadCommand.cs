using CleanArchitecture.Application.Common.Interfaces;
using CleanArchitecture.Application.Common.Models;
using CleanArchitecture.Domain.Entities;
using Mediator;

namespace CleanArchitecture.Application.Features.Notifications.Commands.MarkAllAsRead;

/// <summary>
/// Command untuk menandai seluruh notifikasi milik pengguna aktif sebagai telah dibaca
/// </summary>
public record MarkAllNotificationsAsReadCommand : IRequest<Result>;

/// <summary>
/// Handler untuk MarkAllNotificationsAsReadCommand (menggunakan IUnitOfWork sesuai konvensi CQRS Write-Side).
/// </summary>
public class MarkAllNotificationsAsReadCommandHandler : IRequestHandler<MarkAllNotificationsAsReadCommand, Result>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUserService;

    public MarkAllNotificationsAsReadCommandHandler(
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUserService)
    {
        _unitOfWork = unitOfWork;
        _currentUserService = currentUserService;
    }

    public async ValueTask<Result> Handle(MarkAllNotificationsAsReadCommand request, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId;
        var repository = _unitOfWork.Repository<Notification>();

        var unreadNotifications = await repository.FindAsync(
            n => (n.UserId == userId || n.UserId == null) && !n.IsRead,
            cancellationToken);

        if (unreadNotifications.Count > 0)
        {
            var now = DateTime.UtcNow;
            foreach (var notification in unreadNotifications)
            {
                notification.MarkAsRead(now);
                repository.Update(notification);
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }
}
