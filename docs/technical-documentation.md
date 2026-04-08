# BaseProject — Modular Monolith Technical Documentation

## Architecture Overview

BaseProject is a **Modular Monolith** template built on **.NET 10** with **Clean Architecture** and **Domain-Driven Design (DDD)** principles. Each business domain lives in its own independently deployable module, communicating through a shared in-process event bus while sharing a single deployment unit.

```
┌─────────────────────────────────────────────────────────┐
│                    Bootstrapper (API)                     │
│   Program.cs → Middleware Pipeline → Module Endpoints    │
├──────────────┬──────────────┬───────────────────────────┤
│   Identity   │    Sample    │    [Future Modules...]    │
│   Module     │    Module    │                           │
├──────────────┴──────────────┴───────────────────────────┤
│         Shared Infrastructure + SharedKernel             │
├─────────────────────────────────────────────────────────┤
│   PostgreSQL │ Redis │ RabbitMQ │ Keycloak │ MinIO │ ELK│
└─────────────────────────────────────────────────────────┘
```

## Solution Structure

```
BaseProject.sln
├── src/
│   ├── Bootstrapper/
│   │   └── BaseProject.API/              # Entry point, middleware pipeline, DI composition
│   ├── Modules/
│   │   ├── Identity/
│   │   │   ├── BaseProject.Identity.Domain/          # Entities, value objects, domain events
│   │   │   ├── BaseProject.Identity.Application/     # CQRS commands/queries, validators
│   │   │   ├── BaseProject.Identity.Infrastructure/  # EF Core, repositories, external services
│   │   │   └── BaseProject.Identity.Endpoints/       # Minimal API endpoints
│   │   └── Sample/
│   │       ├── BaseProject.Sample.Domain/
│   │       ├── BaseProject.Sample.Application/
│   │       ├── BaseProject.Sample.Infrastructure/
│   │       └── BaseProject.Sample.Endpoints/
│   └── Shared/
│       ├── BaseProject.SharedKernel/     # Base entities, Result pattern, interfaces
│       └── BaseProject.Infrastructure/   # Auth, caching, DB, middleware, outbox, etc.
├── tests/
│   ├── BaseProject.UnitTests/
│   ├── BaseProject.IntegrationTests/     # Testcontainers-based integration tests
│   └── BaseProject.ArchitectureTests/    # NetArchTest-based architecture validation
├── infra/
│   ├── db/init.sql                       # PostgreSQL initialization script
│   ├── keycloak/realm-export.json        # Keycloak realm configuration
│   └── scripts/                          # Build scripts
├── docker-compose.yml                    # Development environment
└── docker-compose.prod.yml               # Production deployment
```

## Module Architecture (per module)

Each module follows the same **4-layer Clean Architecture** pattern:

```
Endpoints → Application → Domain
                ↓
          Infrastructure
```

### Domain Layer
- **Entities** inheriting `BaseEntity` (Id, DomainEvents)
- **Value Objects** (immutable records)
- **Domain Events** inheriting `DomainEvent` (dispatched via MediatR)
- **Repository Interfaces**
- Zero dependencies on infrastructure

### Application Layer
- **Commands/Queries** (CQRS via MediatR `IRequest<T>`)
- **Handlers** per command/query
- **FluentValidation** validators
- References only Domain layer

### Infrastructure Layer
- **EF Core DbContext** per module (schema-per-module isolation)
- **Repository implementations**
- **Module installer** (`AddXxxModule()` extension method)
- Auto-registered with `MigrationRunner` and `OutboxDbContextRegistry`

### Endpoints Layer
- **Minimal API** endpoint definitions
- Implements `IModule` interface (`ConfigureServices`, `ConfigureEndpoints`)
- Registered via `ModuleExtensions.RegisterModules()`

## Technology Stack

| Component | Technology | Version |
|-----------|-----------|---------|
| Runtime | .NET | 10.0 |
| Language | C# | 13 |
| ORM | EF Core + Npgsql | 10.0.0-preview.3 |
| Database | PostgreSQL | 15+ |
| Auth | Keycloak (JWT Bearer) | — |
| CQRS/Mediator | MediatR | 12.4.1 |
| Validation | FluentValidation | 11.11.0 |
| Caching | StackExchange.Redis | 2.8.16 |
| Messaging | MassTransit + RabbitMQ | 8.3.6 |
| Object Storage | MinIO | 6.0.4 |
| Logging | Serilog + Elasticsearch | 9.0.0 |
| Resilience | Microsoft.Extensions.Http.Resilience | 9.5.0 |
| Rate Limiting | AspNetCoreRateLimit | 5.0.0 |
| Mapping | Mapster | 10.0.0 |
| Testing | xUnit, FluentAssertions, Moq, Testcontainers | — |

## Shared Infrastructure Features

### 1. Automatic Database Migrations

**File:** `Infrastructure/Database/MigrationRunner.cs`

All module DbContexts register themselves at startup via `MigrationRunner.RegisterDbContext<TContext>()`. When the application starts, `MigrationRunner.ApplyMigrationsAsync()` discovers all registered contexts and applies pending migrations automatically.

```csharp
// In module installer:
MigrationRunner.RegisterDbContext<SampleDbContext>();

// In Program.cs (runs at startup):
await MigrationRunner.ApplyMigrationsAsync(app.Services);
```

Each module uses a separate PostgreSQL schema (`sample`, `identity`) with its own migration history table.

### 2. Pagination Helper

**File:** `Infrastructure/Database/PaginationExtensions.cs`

Extension methods on `IQueryable<T>` for consistent, efficient paged results:

```csharp
var result = await query.ToPagedResultAsync(page: 1, pageSize: 20, cancellationToken);
// Returns: PagedResult<T> { Items, TotalCount, Page, PageSize, TotalPages, HasPreviousPage, HasNextPage }
```

Supports projection:
```csharp
var result = await query.ToPagedResultAsync(page, pageSize, entity => entity.ToDto(), ct);
```

### 3. Exception Handling Middleware

**File:** `Infrastructure/Middleware/ExceptionHandlingMiddleware.cs`

Catches all unhandled exceptions and returns standardized **RFC 7807 ProblemDetails** responses:

| Exception Type | Status Code | Title |
|---------------|-------------|-------|
| `ValidationException` | 400 | Validation Error (with field-level error details) |
| `ArgumentException` | 400 | Bad Request |
| `UnauthorizedAccessException` | 401 | Unauthorized |
| `KeyNotFoundException` | 404 | Not Found |
| `InvalidOperationException` | 409 | Conflict |
| `OperationCanceledException` | 499 | Client Closed Request |
| `TimeoutException` | 504 | Gateway Timeout |
| All others | 500 | Internal Server Error |

Each response includes `correlationId` and `traceId` for distributed tracing. In Development, 500 errors include full exception details. Validation errors include a structured `errors` dictionary keyed by property name.

### 4. Data Seeding Mechanism

**Files:** `SharedKernel/Interfaces/IDataSeeder.cs`, `Infrastructure/Database/DataSeederRunner.cs`

Modules implement `IDataSeeder` to provide seed data:

```csharp
public class SampleDataSeeder : IDataSeeder
{
    public int Order => 1; // Controls execution order
    public async Task SeedAsync(CancellationToken ct) { /* seed logic */ }
}
```

Register in DI: `services.AddScoped<IDataSeeder, SampleDataSeeder>();`

`DataSeederRunner.RunSeedersAsync()` discovers all registered seeders and executes them in order at startup.

### 5. Notification/Email Abstraction

**Files:** `SharedKernel/Interfaces/INotificationService.cs`, `Infrastructure/Notifications/LogEmailService.cs`

Modules depend on the `INotificationService` interface for sending emails:

```csharp
public interface INotificationService
{
    Task SendEmailAsync(EmailMessage message, CancellationToken ct);
    Task SendBulkEmailAsync(IEnumerable<EmailMessage> messages, CancellationToken ct);
}
```

Default implementation (`LogEmailService`) logs emails to Serilog. Replace with SMTP/SendGrid/SES in production by swapping the DI registration.

`EmailMessage` is an immutable record with `To`, `Subject`, `Body`, `IsHtml`, optional `From`, `Cc`, `Bcc`, and file `Attachments`.

### 6. Request/Response Logging Middleware

**File:** `Infrastructure/Middleware/RequestResponseLoggingMiddleware.cs`

Automatically logs every HTTP request and response:
- Method, path, query string, source IP
- Request body size (debug-level body content)
- Response status code and duration (ms)
- Error responses (4xx/5xx) logged at Warning/Error level with body content
- Sensitive headers (`Authorization`, `Cookie`) are never logged
- Adds CorrelationId to all log entries via Serilog `LogContext`
- Skips `/health` and `/swagger` paths

### 7. FluentValidation Shared Rules

**File:** `SharedKernel/Validation/SharedValidationRules.cs`

Reusable validation rules used across modules:

| Rule | Description |
|------|-------------|
| `ValidEmail()` | Email format validation |
| `OptionalEmail()` | Email validation when non-empty |
| `ValidGuid()` | Valid GUID format |
| `SafeString()` | Rejects `<script>`, `javascript:`, `on*=` patterns (XSS prevention) |
| `ValidPhoneNumber()` | International phone format (+1-999-000-0000) |
| `ValidUrl()` | Must be absolute `http://` or `https://` |
| `StrongPassword()` | Min 8 chars, upper, lower, digit, special char |
| `ValidPage()` | Page number ≥ 1 |
| `ValidPageSize(max)` | Page size 1–max (default 100) |

Usage:
```csharp
public class MyValidator : AbstractValidator<MyRequest>
{
    public MyValidator()
    {
        RuleFor(x => x.Email).ValidEmail();
        RuleFor(x => x.Name).SafeString().MaximumLength(100);
        RuleFor(x => x.Page).ValidPage();
    }
}
```

### 8. Resilience & Retry (Polly/HttpResilience)

**File:** `Infrastructure/Resilience/ResilienceExtensions.cs`

Microsoft HttpResilience (built on Polly v8) integration for external service calls:

```csharp
// Named client with resilience:
services.AddResilientHttpClient("PaymentGateway", "https://api.payment.com");

// Or from appsettings.json:
// "HttpClients": { "PaymentGateway": { "BaseAddress": "https://api.payment.com" } }
services.AddResilientHttpClients(configuration);
```

Default policies:
- **Retry**: 3 attempts, exponential backoff (500ms base), jitter
- **Circuit Breaker**: Opens after 5+ failures in 30s window, 15s break duration
- **Timeout**: 10s per attempt, 30s total

### 9. Outbox Pattern

**Files:** `Infrastructure/Outbox/OutboxMessage.cs`, `OutboxMessageConfiguration.cs`, `OutboxProcessor.cs`

Ensures **at-least-once delivery** of integration events:

1. Domain operation + `OutboxMessage` saved in the **same database transaction**
2. `OutboxProcessor` (BackgroundService) polls unprocessed messages every 5 seconds
3. Deserializes and publishes events via MediatR `IPublisher`
4. Max 3 retries, batch size 20 per poll

Each module includes `OutboxMessages` table in its schema:
```csharp
// In module DbContext:
public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

// In OnModelCreating:
modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
```

Creating outbox messages:
```csharp
var outbox = OutboxMessage.Create(new OrderPlacedEvent(orderId));
dbContext.OutboxMessages.Add(outbox);
await dbContext.SaveChangesAsync(ct); // same transaction as domain entities
```

### 10. IClock / DateTime Abstraction

**Files:** `SharedKernel/Interfaces/IClock.cs`, `Infrastructure/Clock/SystemClock.cs`

All time operations use the `IClock` interface instead of `DateTime.UtcNow` directly — enabling deterministic time control in tests:

```csharp
public interface IClock
{
    DateTime UtcNow { get; }
}

// Default: SystemClock (registered as singleton)
public sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
```

**Replaced usages:**
- `BaseDbContext` (audit timestamps, soft-delete timestamps)
- `OutboxMessage.Create()` (occurrence timestamp)
- `OutboxProcessor` (processed-on timestamps)

In tests, inject a fake:
```csharp
var fakeClock = new FakeClock(new DateTime(2025, 1, 1));
services.AddSingleton<IClock>(fakeClock);
```

### 11. Specification Pattern

**Files:** `SharedKernel/Domain/Specification.cs`, `Infrastructure/Database/SpecificationExtensions.cs`

Composable, reusable query specifications to avoid scattered LINQ filters:

```csharp
// Define a specification
public sealed class ActiveSamplesSpec : Specification<SampleEntity>
{
    public ActiveSamplesSpec(string? searchTerm = null)
    {
        Criteria = s => !s.IsDeleted;
        OrderByDescending = s => s.CreatedAt;
        AsNoTracking = true;

        if (!string.IsNullOrWhiteSpace(searchTerm))
            Criteria = s => !s.IsDeleted && s.Name.Contains(searchTerm);
    }
}

// Use in repository
var samples = await dbContext.Samples.ToListAsync(new ActiveSamplesSpec("test"), ct);

// Compose with And/Or
var spec = new ActiveSamplesSpec().And(new RecentItemsSpec());
var results = await dbContext.Samples.Apply(spec).ToListAsync(ct);
```

Specification properties:
| Property | Description |
|----------|-------------|
| `Criteria` | Where clause expression |
| `Includes` | Navigation property includes |
| `IncludeStrings` | String-based includes |
| `OrderBy` / `OrderByDescending` | Sorting |
| `Take` / `Skip` | Pagination |
| `AsNoTracking` | Disable change tracking (default: true) |

### 12. Idempotency Key Middleware

**File:** `Infrastructure/Middleware/IdempotencyMiddleware.cs`

Prevents duplicate side effects from network retries on mutating requests (POST, PUT, PATCH):

1. Client sends `Idempotency-Key: {guid}` header
2. Middleware checks Redis cache for the key
3. **Cache hit** → returns cached response immediately (no handler execution)
4. **Cache miss** → executes handler, caches successful (2xx) response for 24 hours

```
# First request:
POST /api/v1/orders
Idempotency-Key: 550e8400-e29b-41d4-a716-446655440000
→ 201 Created (executed + cached)

# Duplicate request (same key):
POST /api/v1/orders
Idempotency-Key: 550e8400-e29b-41d4-a716-446655440000
→ 201 Created (served from cache, no duplicate order)
```

Requirements:
- Redis must be configured (`ConnectionStrings:Redis`) for cache storage
- Only 2xx responses are cached; error responses always re-execute
- GET/DELETE/OPTIONS requests are not intercepted

## Middleware Pipeline

Order matters — applied in `Program.cs`:

```
1. CorrelationIdMiddleware     → Generates/propagates X-Correlation-Id
2. RequestResponseLoggingMiddleware → Logs request/response details
3. RequestTimingMiddleware     → Measures and logs request duration
4. ExceptionHandlingMiddleware → Catches exceptions → ProblemDetails
5. IdempotencyMiddleware       → Caches POST/PUT/PATCH responses by Idempotency-Key
6. UseIpRateLimiting           → Rate limiting per IP
7. UseAuthentication           → JWT Bearer (Keycloak)
8. UseAuthorization            → Policy-based authorization
```

## Database Strategy

- **Schema-per-module**: Each module owns its schema (`sample`, `identity`)
- **Separate migration histories**: `__EFMigrationsHistory` per schema
- **Soft delete**: All entities implementing `ISoftDeletable` are soft-deleted (IsDeleted flag)
- **Audit trail**: `IAuditableEntity` entities get CreatedAt/By, LastModifiedAt/By automatically
- **Domain events**: Dispatched after `SaveChangesAsync` via MediatR
- **IClock abstraction**: All time operations use `IClock` (inject `SystemClock` in prod, fake in tests)

## Authentication & Authorization

- **Keycloak** as identity provider
- **JWT Bearer** authentication configured in `Auth/AuthExtensions.cs`
- Token validation: issuer, audience, lifetime
- `ICurrentUser` interface injected everywhere for current user context
- `RequireAuth` extension method for endpoint-level authorization

## Event Bus

- **MassTransit** with RabbitMQ transport
- In-process domain events via MediatR (synchronous, same transaction)
- Integration events via Outbox Pattern (asynchronous, at-least-once delivery)

## Caching

- **Redis** via StackExchange.Redis
- `ICacheService` interface with `GetAsync<T>`, `SetAsync`, `RemoveAsync`
- Configuration in `appsettings.json` → `ConnectionStrings:Redis`

## Object Storage

- **MinIO** (S3-compatible) for file storage
- `IStorageService` interface for upload/download/delete operations
- Configuration in `appsettings.json` → `MinIO` section

## Logging & Observability

- **Serilog** structured logging
- **Elasticsearch** sink for centralized log storage
- **CorrelationId** propagated across all middleware and log entries
- Request/response logging middleware for API audit trail

## Health Checks

| Endpoint | Purpose | Checks |
|----------|---------|--------|
| `/health` | Liveness | None (always returns 200 if app is running) |
| `/health/ready` | Readiness | PostgreSQL, Redis, RabbitMQ, Elasticsearch |
| `/health/live` | Kubernetes liveness probe | None |

## Testing Strategy

### Unit Tests (`BaseProject.UnitTests`)
- Entity behavior, domain logic, Result pattern
- No infrastructure dependencies

### Integration Tests (`BaseProject.IntegrationTests`)
- Uses **Testcontainers** (PostgreSQL in Docker)
- `CustomWebApplicationFactory` for real HTTP testing
- AutoMigration runs against test database

### Architecture Tests (`BaseProject.ArchitectureTests`)
- **NetArchTest** validates dependency rules:
  - Domain must not depend on Infrastructure or Application
  - SharedKernel must not depend on any module
  - Modules must not cross-reference each other

## Adding a New Module

1. Create 4 projects following the naming convention:
   ```
   BaseProject.{ModuleName}.Domain
   BaseProject.{ModuleName}.Application
   BaseProject.{ModuleName}.Infrastructure
   BaseProject.{ModuleName}.Endpoints
   ```

2. Create entities in Domain inheriting `BaseEntity`

3. Create commands/queries in Application using MediatR

4. Create DbContext in Infrastructure inheriting `BaseDbContext`:
   ```csharp
   public sealed class OrderDbContext(...) : BaseDbContext(...)
   {
       protected override string SchemaName => "orders";
       public DbSet<Order> Orders => Set<Order>();
       public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
   }
   ```

5. Create module installer in Infrastructure:
   ```csharp
   public static class OrderModuleInstaller
   {
       public static IServiceCollection AddOrderModule(this IServiceCollection services, IConfiguration config)
       {
           services.AddDbContext<OrderDbContext>(...);
           MigrationRunner.RegisterDbContext<OrderDbContext>();
           OutboxDbContextRegistry.Register<OrderDbContext>();
           // Register repositories, validators, etc.
           return services;
       }
   }
   ```

6. Implement `IModule` in Endpoints:
   ```csharp
   public class OrderModule : IModule
   {
       public void ConfigureServices(IServiceCollection services, IConfiguration config)
           => services.AddOrderModule(config);
       public void ConfigureEndpoints(IEndpointRouteBuilder endpoints) { /* ... */ }
   }
   ```

7. Add project references to `BaseProject.API.csproj`

8. Add architecture tests for the new module

## Configuration

All settings in `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=...;Database=baseproject;...",
    "Redis": "localhost:6379"
  },
  "Auth": { "Authority": "...", "Audience": "..." },
  "RabbitMQ": { "Host": "localhost", "Username": "...", "Password": "..." },
  "Elasticsearch": { "Url": "http://localhost:9200" },
  "MinIO": { "Endpoint": "...", "AccessKey": "...", "SecretKey": "...", "BucketName": "..." },
  "HttpClients": {
    "ServiceName": { "BaseAddress": "https://api.example.com" }
  }
}
```

Environment-specific overrides: `appsettings.{Environment}.json`

## Docker

```bash
# Development (with all infra services)
docker-compose up -d

# Production build
docker-compose -f docker-compose.prod.yml up -d
```

Services: PostgreSQL, Redis, RabbitMQ, Keycloak, Elasticsearch, Kibana, MinIO
