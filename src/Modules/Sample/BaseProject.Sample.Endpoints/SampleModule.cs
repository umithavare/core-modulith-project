using BaseProject.Infrastructure.Modules;
using BaseProject.Sample.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BaseProject.Sample.Endpoints;

public sealed class SampleModule : IModule
{
    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddSampleModule(configuration);
    }

    public void ConfigureEndpoints(IEndpointRouteBuilder endpoints)
    {
        SampleEndpoints.Map(endpoints);
    }
}
