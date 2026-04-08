using BaseProject.SharedKernel.Domain;

namespace BaseProject.Identity.Domain.Events;

public sealed record UserCreatedDomainEvent(
    Guid UserId,
    string KeycloakId,
    string DisplayName,
    string Email) : DomainEvent;
