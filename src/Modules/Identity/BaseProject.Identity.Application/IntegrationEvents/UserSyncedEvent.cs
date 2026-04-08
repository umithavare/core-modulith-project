using BaseProject.SharedKernel.Domain;

namespace BaseProject.Identity.Application.IntegrationEvents;

public sealed record UserSyncedEvent(
    Guid UserId,
    string KeycloakId,
    string DisplayName,
    string Email) : IntegrationEvent;
