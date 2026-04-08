using BaseProject.Identity.Domain.Entities;
using BaseProject.Infrastructure.Database;
using BaseProject.Infrastructure.Outbox;
using BaseProject.SharedKernel.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace BaseProject.Identity.Infrastructure.Persistence;

public sealed class IdentityDbContext(
    DbContextOptions<IdentityDbContext> options,
    ICurrentUser currentUser,
    IPublisher publisher,
    IClock clock)
    : BaseDbContext(options, currentUser, publisher, clock)
{
    protected override string SchemaName => "identity";

    public DbSet<ApplicationUser> Users => Set<ApplicationUser>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());

        modelBuilder.Entity<ApplicationUser>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.HasIndex(e => e.KeycloakId).IsUnique();
            entity.HasIndex(e => e.Email).IsUnique();

            entity.Property(e => e.KeycloakId).IsRequired().HasMaxLength(255);
            entity.Property(e => e.DisplayName).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Email).IsRequired().HasMaxLength(320);
            entity.Property(e => e.AvatarUrl).HasMaxLength(2000);
            entity.Property(e => e.PhoneNumber).HasMaxLength(20);

            entity.HasQueryFilter(e => !e.IsDeleted);
        });
    }
}
