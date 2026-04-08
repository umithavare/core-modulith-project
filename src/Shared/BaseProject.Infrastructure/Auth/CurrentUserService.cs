using System.Security.Claims;
using BaseProject.SharedKernel.Interfaces;
using Microsoft.AspNetCore.Http;

namespace BaseProject.Infrastructure.Auth;

public sealed class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    private readonly ClaimsPrincipal? _user = httpContextAccessor.HttpContext?.User;

    public string? UserId => _user?.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? _user?.FindFirstValue("sub");

    public string? UserName => _user?.FindFirstValue("preferred_username")
        ?? _user?.FindFirstValue(ClaimTypes.Name);

    public string? Email => _user?.FindFirstValue(ClaimTypes.Email)
        ?? _user?.FindFirstValue("email");

    public IReadOnlyCollection<string> Roles =>
        _user?.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList().AsReadOnly()
        ?? new List<string>().AsReadOnly();

    public bool IsAuthenticated => _user?.Identity?.IsAuthenticated ?? false;

    public bool IsInRole(string role) => _user?.IsInRole(role) ?? false;
}
