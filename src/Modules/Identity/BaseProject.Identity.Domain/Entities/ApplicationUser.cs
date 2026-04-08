using BaseProject.SharedKernel.Domain;

namespace BaseProject.Identity.Domain.Entities;

public sealed class ApplicationUser : AggregateRoot, IAuditableEntity, ISoftDeletable
{
    private ApplicationUser() { } // EF Core

    public string KeycloakId { get; private set; } = default!;
    public string DisplayName { get; private set; } = default!;
    public string Email { get; private set; } = default!;
    public string? AvatarUrl { get; private set; }
    public string? PhoneNumber { get; private set; }
    public DateTime? LastLoginAt { get; private set; }

    // IAuditableEntity
    public DateTime CreatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime? LastModifiedAt { get; set; }
    public string? LastModifiedBy { get; set; }

    // ISoftDeletable
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public string? DeletedBy { get; set; }

    public static ApplicationUser CreateFromKeycloak(
        string keycloakId, string displayName, string email)
    {
        var user = new ApplicationUser
        {
            KeycloakId = keycloakId,
            DisplayName = displayName,
            Email = email,
            LastLoginAt = DateTime.UtcNow
        };

        user.AddDomainEvent(new Events.UserCreatedDomainEvent(user.Id, keycloakId, displayName, email));
        return user;
    }

    public void UpdateProfile(string displayName, string? phoneNumber, string? avatarUrl)
    {
        DisplayName = displayName;
        PhoneNumber = phoneNumber;
        AvatarUrl = avatarUrl;
    }

    public void RecordLogin()
    {
        LastLoginAt = DateTime.UtcNow;
    }
}
