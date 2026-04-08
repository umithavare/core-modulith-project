using BaseProject.Infrastructure.Database;
using BaseProject.Infrastructure.Outbox;
using BaseProject.Sample.Domain.Entities;
using BaseProject.SharedKernel.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace BaseProject.Sample.Infrastructure.Persistence;

public sealed class SampleDbContext(
    DbContextOptions<SampleDbContext> options,
    ICurrentUser currentUser,
    IPublisher publisher,
    IClock clock)
    : BaseDbContext(options, currentUser, publisher, clock)
{
    protected override string SchemaName => "sample";

    public DbSet<SampleEntity> Samples => Set<SampleEntity>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());

        modelBuilder.Entity<SampleEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.HasQueryFilter(e => !e.IsDeleted);
        });
    }
}
