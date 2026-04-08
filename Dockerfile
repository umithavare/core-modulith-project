# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:10.0-preview AS build
WORKDIR /src

# Copy solution and project files first for layer caching
COPY Directory.Build.props Directory.Packages.props BaseProject.sln ./
COPY src/Bootstrapper/BaseProject.API/BaseProject.API.csproj src/Bootstrapper/BaseProject.API/
COPY src/Shared/BaseProject.SharedKernel/BaseProject.SharedKernel.csproj src/Shared/BaseProject.SharedKernel/
COPY src/Shared/BaseProject.Infrastructure/BaseProject.Infrastructure.csproj src/Shared/BaseProject.Infrastructure/
COPY src/Modules/Identity/BaseProject.Identity.Domain/BaseProject.Identity.Domain.csproj src/Modules/Identity/BaseProject.Identity.Domain/
COPY src/Modules/Identity/BaseProject.Identity.Application/BaseProject.Identity.Application.csproj src/Modules/Identity/BaseProject.Identity.Application/
COPY src/Modules/Identity/BaseProject.Identity.Infrastructure/BaseProject.Identity.Infrastructure.csproj src/Modules/Identity/BaseProject.Identity.Infrastructure/
COPY src/Modules/Identity/BaseProject.Identity.Endpoints/BaseProject.Identity.Endpoints.csproj src/Modules/Identity/BaseProject.Identity.Endpoints/
COPY src/Modules/Sample/BaseProject.Sample.Domain/BaseProject.Sample.Domain.csproj src/Modules/Sample/BaseProject.Sample.Domain/
COPY src/Modules/Sample/BaseProject.Sample.Application/BaseProject.Sample.Application.csproj src/Modules/Sample/BaseProject.Sample.Application/
COPY src/Modules/Sample/BaseProject.Sample.Infrastructure/BaseProject.Sample.Infrastructure.csproj src/Modules/Sample/BaseProject.Sample.Infrastructure/
COPY src/Modules/Sample/BaseProject.Sample.Endpoints/BaseProject.Sample.Endpoints.csproj src/Modules/Sample/BaseProject.Sample.Endpoints/
COPY tests/BaseProject.UnitTests/BaseProject.UnitTests.csproj tests/BaseProject.UnitTests/
COPY tests/BaseProject.IntegrationTests/BaseProject.IntegrationTests.csproj tests/BaseProject.IntegrationTests/
COPY tests/BaseProject.ArchitectureTests/BaseProject.ArchitectureTests.csproj tests/BaseProject.ArchitectureTests/

# Restore
RUN dotnet restore

# Copy everything and build
COPY . .
RUN dotnet publish src/Bootstrapper/BaseProject.API/BaseProject.API.csproj -c Release -o /app/publish --no-restore

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0-preview AS runtime
WORKDIR /app

# Security: non-root user
RUN groupadd -r appuser && useradd -r -g appuser appuser \
    && apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .

# Health check
HEALTHCHECK --interval=30s --timeout=5s --start-period=10s --retries=3 \
    CMD curl -f http://localhost:8080/health || exit 1

USER appuser
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "BaseProject.API.dll"]
