using BaseProject.Infrastructure.Modules;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BaseProject.Infrastructure.Extensions;

public static class ModuleExtensions
{
    private static readonly List<IModule> RegisteredModules = [];

    public static IServiceCollection RegisterModule<TModule>(
        this IServiceCollection services, IConfiguration configuration)
        where TModule : IModule, new()
    {
        var module = new TModule();
        module.ConfigureServices(services, configuration);
        RegisteredModules.Add(module);
        return services;
    }

    public static IApplicationBuilder UseModuleMiddlewares(this IApplicationBuilder app)
    {
        foreach (var module in RegisteredModules)
        {
            module.ConfigureMiddleware(app);
        }
        return app;
    }

    public static IEndpointRouteBuilder MapModuleEndpoints(this IEndpointRouteBuilder endpoints)
    {
        foreach (var module in RegisteredModules)
        {
            module.ConfigureEndpoints(endpoints);
        }
        return endpoints;
    }
}
