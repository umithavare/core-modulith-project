namespace BaseProject.Identity.Application.DTOs;

public sealed record UserResponse(
    Guid Id,
    string KeycloakId,
    string DisplayName,
    string Email,
    string? AvatarUrl,
    string? PhoneNumber,
    DateTime? LastLoginAt);
