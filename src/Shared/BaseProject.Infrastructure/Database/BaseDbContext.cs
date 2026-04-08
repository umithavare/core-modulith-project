using BaseProject.SharedKernel.Domain;
using BaseProject.SharedKernel.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace BaseProject.Infrastructure.Database;

public abstract class BaseDbContext(
    DbContextOptions options,
    ICurrentUser currentUser,
    IPublisher publisher,
    IClock clock) : DbContext(options), IUnitOfWork
{
    protected abstract string SchemaName { get; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(SchemaName);

        // DomainEvent is a transient in-memory concept, not a persisted entity
        modelBuilder.Ignore<DomainEvent>();

        base.OnModelCreating(modelBuilder);
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ApplyAuditInfo();
        ApplySoftDelete();

        var domainEvents = GetDomainEvents();
        var result = await base.SaveChangesAsync(cancellationToken);

        await DispatchDomainEvents(domainEvents, cancellationToken);

        return result;
    }

    private void ApplyAuditInfo()
    {
        var entries = ChangeTracker.Entries<IAuditableEntity>();
        var now = clock.UtcNow;
        var userId = currentUser.UserId;

        foreach (var entry in entries)
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedAt = now;
                    entry.Entity.CreatedBy = userId;
                    break;
                case EntityState.Modified:
                    entry.Entity.LastModifiedAt = now;
                    entry.Entity.LastModifiedBy = userId;
                    break;
            }
        }
    }

    private void ApplySoftDelete()
    {
        var entries = ChangeTracker.Entries<ISoftDeletable>()
            .Where(e => e.State == EntityState.Deleted);

        foreach (var entry in entries)
        {
            entry.State = EntityState.Modified;
            entry.Entity.IsDeleted = true;
            entry.Entity.DeletedAt = clock.UtcNow;
            entry.Entity.DeletedBy = currentUser.UserId;
        }
    }

    private List<DomainEvent> GetDomainEvents()
    {
        var entities = ChangeTracker.Entries<BaseEntity>()
            .Where(e => e.Entity.DomainEvents.Count != 0)
            .Select(e => e.Entity)
            .ToList();

        var events = entities.SelectMany(e => e.DomainEvents).ToList();
        entities.ForEach(e => e.ClearDomainEvents());

        return events;
    }

    private async Task DispatchDomainEvents(
        List<DomainEvent> domainEvents,
        CancellationToken cancellationToken)
    {
        foreach (var domainEvent in domainEvents)
        {
            await publisher.Publish(domainEvent, cancellationToken);
        }
    }
}
