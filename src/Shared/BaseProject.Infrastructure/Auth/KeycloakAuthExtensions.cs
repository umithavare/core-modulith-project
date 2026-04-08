using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace BaseProject.Infrastructure.Auth;

public static class KeycloakAuthExtensions
{
    public static IServiceCollection AddKeycloakAuth(this IServiceCollection services, IConfiguration configuration)
    {
        var authority = configuration["Auth:Authority"]
            ?? throw new InvalidOperationException("Auth:Authority is not configured.");

        var audience = configuration["Auth:Audience"]
            ?? throw new InvalidOperationException("Auth:Audience is not configured.");

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.Authority = authority;
            options.Audience = audience;
            options.RequireHttpsMetadata = false; // dev only, override in prod

            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ClockSkew = TimeSpan.FromSeconds(30)
            };

            options.Events = new JwtBearerEvents
            {
                OnTokenValidated = context =>
                {
                    // Map Keycloak resource_access roles to ClaimTypes.Role
                    MapKeycloakRoles(context, audience);
                    return Task.CompletedTask;
                }
            };
        });

        services.AddAuthorization();
        return services;
    }

    private static void MapKeycloakRoles(TokenValidatedContext context, string audience)
    {
        var identity = context.Principal?.Identity as ClaimsIdentity;
        if (identity is null) return;

        // Extract roles from resource_access.{audience}.roles
        var resourceAccess = context.Principal?.FindFirst("resource_access");
        if (resourceAccess is null) return;

        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(resourceAccess.Value);
            if (doc.RootElement.TryGetProperty(audience, out var client) &&
                client.TryGetProperty("roles", out var roles))
            {
                foreach (var role in roles.EnumerateArray())
                {
                    var roleValue = role.GetString();
                    if (!string.IsNullOrEmpty(roleValue))
                    {
                        identity.AddClaim(new Claim(ClaimTypes.Role, roleValue));
                    }
                }
            }
        }
        catch
        {
            // Silently ignore malformed resource_access
        }
    }
}
