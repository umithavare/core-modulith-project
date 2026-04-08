using BaseProject.Identity.Endpoints;
using BaseProject.Infrastructure.Database;
using BaseProject.Infrastructure.Extensions;
using BaseProject.Infrastructure.HealthChecks;
using BaseProject.Infrastructure.Logging;
using BaseProject.Infrastructure.Middleware;
using BaseProject.Sample.Endpoints;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Serilog
builder.Host.UseCustomSerilog();

// Shared Infrastructure (Auth, Redis, RabbitMQ, MassTransit, MinIO, Rate Limiting, Swagger, HealthChecks)
builder.Services.AddSharedInfrastructure(builder.Configuration);

// Module Registration
builder.Services.RegisterModule<IdentityModule>(builder.Configuration);
builder.Services.RegisterModule<SampleModule>(builder.Configuration);

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("Default", policy =>
    {
        var origins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>()
            ?? ["http://localhost:3000", "http://localhost:5173"];

        policy.WithOrigins(origins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

var app = builder.Build();

// Middleware Pipeline (order matters!)
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<RequestResponseLoggingMiddleware>();
app.UseMiddleware<RequestTimingMiddleware>();
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseMiddleware<BaseProject.Infrastructure.Middleware.IdempotencyMiddleware>();

// Swagger (all environments for now, restrict in prod if needed)
if (app.Environment.IsDevelopment() || app.Environment.IsStaging())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "BaseProject API v1");
        options.RoutePrefix = "swagger";
        options.DocumentTitle = "BaseProject API Documentation";
        options.DisplayRequestDuration();
        options.EnableDeepLinking();
        options.EnableFilter();
        options.ShowExtensions();
    });
}

app.UseCors("Default");
app.UseAuthentication();
app.UseAuthorization();

// Module Middlewares
app.UseModuleMiddlewares();

// Module Endpoints
app.MapModuleEndpoints();

// Health Checks
app.MapCustomHealthChecks();

// Root endpoint
app.MapGet("/", () => Results.Ok(new
{
    Application = "BaseProject API",
    Version = "1.0.0",
    Environment = app.Environment.EnvironmentName,
    Documentation = "/swagger"
}))
.WithTags("Root")
.AllowAnonymous();

// Auto-apply pending database migrations
await MigrationRunner.ApplyMigrationsAsync(app.Services);

// Run data seeders
await DataSeederRunner.RunSeedersAsync(app.Services);

app.Run();

// Required for Integration Tests (WebApplicationFactory)
namespace BaseProject.API
{
    public partial class Program;
}
