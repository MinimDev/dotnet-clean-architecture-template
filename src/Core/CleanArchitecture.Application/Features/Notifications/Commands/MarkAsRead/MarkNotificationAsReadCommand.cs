using CleanArchitecture.Application.Common.Interfaces;
using CleanArchitecture.Application.Common.Models;
using CleanArchitecture.Domain.Entities;
using Mediator;

namespace CleanArchitecture.Application.Features.Notifications.Commands.MarkAsRead;

/// <summary>
/// Command untuk menandai satu notifikasi sebagai telah dibaca
/// </summary>
public record MarkNotificationAsReadCommand(Guid Id) : IRequest<Result>;

/// <summary>
/// Handler untuk MarkNotificationAsReadCommand (menggunakan IUnitOfWork sesuai konvensi CQRS Write-Side).
/// </summary>
public class MarkNotificationAsReadCommandHandler : IRequestHandler<MarkNotificationAsReadCommand, Result>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUserService;

    public MarkNotificationAsReadCommandHandler(
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUserService)
    {
        _unitOfWork = unitOfWork;
        _currentUserService = currentUserService;
    }

    public async ValueTask<Result> Handle(MarkNotificationAsReadCommand request, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId;
        var repository = _unitOfWork.Repository<Notification>();

        var notification = await repository.GetByIdAsync(request.Id, cancellationToken);
        if (notification == null)
        {
            return Result.Failure($"Notification with ID '{request.Id}' was not found.");
        }

        // Validasi otorisasi kepemilikan notifikasi
        if (notification.UserId != null && notification.UserId != userId)
        {
            return Result.Failure("You are not authorized to modify this notification.");
        }

        notification.MarkAsRead();
        repository.Update(notification);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
