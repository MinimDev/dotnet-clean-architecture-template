using CleanArchitecture.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CleanArchitecture.Application.Common.Interfaces;

/// <summary>
/// Abstraksi read-side untuk <c>ApplicationDbContext</c> (CQRS Query Convention).
/// <para>
/// KONVENSI ARSITEKTUR:
/// <list type="bullet">
///   <item><b>Queries (<c>*.Queries.*</c>):</b> Menggunakan <see cref="IApplicationDbContext"/> secara read-only dengan <c>AsNoTracking()</c> dan proyeksi langsung ke DTO.</item>
///   <item><b>Commands (<c>*.Commands.*</c>):</b> Dilarang menyuntikkan <see cref="IApplicationDbContext"/>; wajib menggunakan <see cref="IUnitOfWork"/> dan <see cref="IRepository{T}"/>.</item>
///   <item><c>SaveChangesAsync</c> sengaja tidak diekspos di interface ini sehingga seluruh mutasi state hanya melewati satu pintu transaksi (<see cref="IUnitOfWork"/>).</item>
/// </list>
/// </para>
/// </summary>
public interface IApplicationDbContext
{
#if (IncludeSample)
    DbSet<Product> Products { get; }
#endif
    DbSet<AuditLog> AuditLogs { get; }
    DbSet<AppSetting> AppSettings { get; }
    DbSet<Notification> Notifications { get; }
}
