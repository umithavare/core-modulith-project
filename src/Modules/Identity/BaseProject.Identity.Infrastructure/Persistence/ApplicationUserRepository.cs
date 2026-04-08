using BaseProject.Identity.Domain.Entities;
using BaseProject.Identity.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace BaseProject.Identity.Infrastructure.Persistence;

public sealed class ApplicationUserRepository(IdentityDbContext dbContext) : IApplicationUserRepository
{
    public async Task<ApplicationUser?> GetByIdAsync(
        Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

    public async Task<ApplicationUser?> GetByKeycloakIdAsync(
        string keycloakId, CancellationToken cancellationToken = default) =>
        await dbContext.Users.FirstOrDefaultAsync(u => u.KeycloakId == keycloakId, cancellationToken);

    public async Task<bool> ExistsByKeycloakIdAsync(
        string keycloakId, CancellationToken cancellationToken = default) =>
        await dbContext.Users.AnyAsync(u => u.KeycloakId == keycloakId, cancellationToken);

    public async Task AddAsync(
        ApplicationUser user, CancellationToken cancellationToken = default) =>
        await dbContext.Users.AddAsync(user, cancellationToken);

    public void Update(ApplicationUser user) =>
        dbContext.Users.Update(user);
}
