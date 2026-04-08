using BaseProject.Identity.Domain.Entities;

namespace BaseProject.Identity.Domain.Repositories;

public interface IApplicationUserRepository
{
    Task<ApplicationUser?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ApplicationUser?> GetByKeycloakIdAsync(string keycloakId, CancellationToken cancellationToken = default);
    Task<bool> ExistsByKeycloakIdAsync(string keycloakId, CancellationToken cancellationToken = default);
    Task AddAsync(ApplicationUser user, CancellationToken cancellationToken = default);
    void Update(ApplicationUser user);
}
