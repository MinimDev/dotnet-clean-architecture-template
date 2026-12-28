using CleanArchitecture.Application.Common.Interfaces;
using CleanArchitecture.Application.Common.Models;
using CleanArchitecture.Domain.Entities;
using CleanArchitecture.Domain.Exceptions;
using Mediator;

namespace CleanArchitecture.Application.Features.Products.Commands.CreateProduct;

/// <summary>
/// Handler untuk CreateProductCommand.
/// Hanya menangkap <see cref="DomainException"/> (kegagalan aturan bisnis).
/// Kegagalan infrastruktur/DB dibiarkan naik ke middleware agar ter-log dan mencegah
/// <c>DomainEventPublishingBehaviour</c> mem-publish event untuk transaksi yang gagal.
/// </summary>
public class CreateProductCommandHandler : IRequestHandler<CreateProductCommand, Result<Guid>>
{
    private readonly IUnitOfWork _unitOfWork;

    public CreateProductCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async ValueTask<Result<Guid>> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var product = Product.Create(
                request.Name,
                request.Description,
                request.Price,
                request.Stock
            );

            _unitOfWork.Repository<Product>().Add(product);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return Result<Guid>.Success(product.Id);
        }
        catch (DomainException ex)
        {
            return Result<Guid>.Failure(ex.Message);
        }
    }
}
