using CleanArchitecture.Application.Common.Interfaces;
using CleanArchitecture.Domain.Common;
using CleanArchitecture.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CleanArchitecture.Infrastructure.Persistence;

/// <summary>
/// ApplicationDbContext untuk Entity Framework Core.
/// Mengumpulkan domain event ke antrean internal HANYA setelah <c>base.SaveChangesAsync</c>
/// berhasil dieksekusi, sehingga event dari transaksi yang gagal tidak pernah ter-publish.
/// </summary>
public class ApplicationDbContext : DbContext, IApplicationDbContext
{
    private readonly List<IDomainEvent> _committedDomainEvents = new();

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

#if (IncludeSample)
    public DbSet<Product> Products => Set<Product>();
#endif
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<AppSetting> AppSettings => Set<AppSetting>();
    public DbSet<Notification> Notifications => Set<Notification>();

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        var affected = base.SaveChanges(acceptAllChangesOnSuccess);
        CollectCommittedDomainEvents();
        return affected;
    }

    public override async Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        var affected = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        CollectCommittedDomainEvents();
        return affected;
    }

    /// <summary>
    /// Mengambil dan mengosongkan seluruh domain event dari transaksi yang telah berhasil disimpan.
    /// </summary>
    internal IReadOnlyCollection<IDomainEvent> DequeueCommittedDomainEvents()
    {
        if (_committedDomainEvents.Count == 0)
        {
            return Array.Empty<IDomainEvent>();
        }

        var snapshot = _committedDomainEvents.ToArray();
        _committedDomainEvents.Clear();
        return snapshot;
    }

    private void CollectCommittedDomainEvents()
    {
        var entitiesWithEvents = ChangeTracker
            .Entries<BaseEntity>()
            .Where(e => e.Entity.DomainEvents.Count > 0)
            .Select(e => e.Entity)
            .ToList();

        foreach (var entity in entitiesWithEvents)
        {
            _committedDomainEvents.AddRange(entity.DomainEvents);
            entity.ClearDomainEvents();
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

#if (IncludeSample)
        // Global query filter untuk soft delete
        modelBuilder.Entity<Product>().HasQueryFilter(p => !p.IsDeleted);
#endif

        base.OnModelCreating(modelBuilder);
    }
}
