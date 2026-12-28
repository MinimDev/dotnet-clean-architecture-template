using CleanArchitecture.Domain.Common;

namespace CleanArchitecture.Application.Common.Interfaces;

/// <summary>
/// Abstraksi write-side Unit of Work (CQRS Command Convention).
/// Mengelola akses <see cref="IRepository{T}"/>, batas penyimpanan transaksi (<see cref="SaveChangesAsync"/>),
/// serta pengambilan domain event yang sudah berhasil di-commit.
/// <para>
/// Tidak mengimplementasikan <see cref="IDisposable"/> karena siklus hidup <c>DbContext</c>
/// dimiliki dan dikelola sepenuhnya oleh DI container (Scoped).
/// </para>
/// </summary>
public interface IUnitOfWork
{
    IRepository<T> Repository<T>() where T : BaseEntity;

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Mengambil dan mengosongkan antrean domain events yang dikumpulkan
    /// setelah <see cref="SaveChangesAsync"/> berhasil di-commit ke database.
    /// </summary>
    IReadOnlyCollection<IDomainEvent> GetAndClearDomainEvents();
}
