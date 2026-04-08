# Module Creation Guide

This guide explains how to add a new module to the BaseProject modular monolith.

## Step 1: Create Module Projects

Create 4 projects for your new module (replace `YourModule` with your module name):

```
src/Modules/YourModule/
  BaseProject.YourModule.Domain/
  BaseProject.YourModule.Application/
  BaseProject.YourModule.Infrastructure/
  BaseProject.YourModule.Endpoints/
```

### Project References

- **Domain** -> SharedKernel only
- **Application** -> Domain
- **Infrastructure** -> Application + Shared Infrastructure
- **Endpoints** -> Application + Infrastructure + Shared Infrastructure

## Step 2: Create Database Schema

1. Add schema to `infra/db/init.sql`:
   ```sql
   CREATE SCHEMA IF NOT EXISTS yourmodule;
   GRANT ALL PRIVILEGES ON SCHEMA yourmodule TO baseproject;
   ```

2. Create DbContext with schema name:
   ```csharp
   public sealed class YourModuleDbContext : BaseDbContext
   {
       protected override string SchemaName => "yourmodule";
   }
   ```

## Step 3: Create Module Installer

In Infrastructure project, create `YourModuleInstaller.cs`:
- Register DbContext
- Register repositories
- Register MediatR handlers
- Register FluentValidation validators

## Step 4: Create Module Initializer

In Endpoints project, create `YourModuleModule.cs` implementing `IModuleInitializer`.

## Step 5: Register in Program.cs

```csharp
builder.Services.RegisterModule<YourModuleModule>(builder.Configuration);
```

## Step 6: Add to Solution

```bash
dotnet sln add src/Modules/YourModule/BaseProject.YourModule.Domain/
dotnet sln add src/Modules/YourModule/BaseProject.YourModule.Application/
dotnet sln add src/Modules/YourModule/BaseProject.YourModule.Infrastructure/
dotnet sln add src/Modules/YourModule/BaseProject.YourModule.Endpoints/
```

## Step 7: Add Architecture Tests

Add boundary tests in `BaseProject.ArchitectureTests` to ensure your module doesn't depend on other modules' internals.

## Conventions

- Each module has its own PostgreSQL schema
- Domain events are dispatched via MediatR
- Integration events use IIntegrationEvent for cross-module communication
- Endpoints use Minimal API with group routing
- All entities should implement IAuditableEntity and ISoftDeletable
