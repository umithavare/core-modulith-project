# 🏗️ BaseProject — .NET Modular Monolith Template

A production-ready **Modular Monolith** template built on **.NET 10** following **Clean Architecture** and **Domain-Driven Design (DDD)** principles. Each business domain lives in its own isolated module with a clear boundary, while the whole application is deployed as a single unit.

---

## ✨ Features

- 🧩 **Modular Monolith** — isolated modules with schema-per-module PostgreSQL isolation
- 🏛️ **Clean Architecture** — Domain → Application → Infrastructure → Endpoints layers per module
- 📨 **CQRS + MediatR** — commands/queries with handler-per-use-case
- 🔐 **Keycloak Authentication** — JWT Bearer with pre-configured realm
- 📦 **Outbox Pattern** — at-least-once delivery guarantee for integration events
- 🔄 **Automatic DB Migrations** — all module contexts migrated on startup
- 🧪 **Three Test Projects** — Unit, Integration (Testcontainers), Architecture (NetArchTest)
- 📋 **Specification Pattern** — composable, reusable query specifications
- ⏱️ **IClock Abstraction** — deterministic time control in tests
- 🌐 **Resilience & Retry** — Polly-based retry, circuit breaker, timeout policies
- 📊 **Centralized Logging** — Serilog + Elasticsearch + Kibana
- 🗂️ **Object Storage** — MinIO integration
- ⚡ **Redis Caching** — StackExchange.Redis
- 🐇 **Message Bus** — MassTransit + RabbitMQ for async cross-module events
- 🛡️ **Rate Limiting** — AspNetCoreRateLimit
- 🗺️ **Object Mapping** — Mapster

---

## 🏗️ Architecture Overview

```
┌─────────────────────────────────────────────────────────┐
│                    Bootstrapper (API)                    │
│   Program.cs → Middleware Pipeline → Module Endpoints   │
├──────────────┬──────────────┬──────────────────────────┤
│   Identity   │    Sample    │    [Future Modules...]   │
│   Module     │    Module    │                          │
├──────────────┴──────────────┴──────────────────────────┤
│         Shared Infrastructure + SharedKernel            │
├─────────────────────────────────────────────────────────┤
│  PostgreSQL │ Redis │ RabbitMQ │ Keycloak │ MinIO │ ELK │
└─────────────────────────────────────────────────────────┘
```

Each module follows the same **4-layer pattern**:

```
Endpoints ──► Application ──► Domain
                   │
             Infrastructure
```

---

## 📁 Solution Structure

```
BaseProject.sln
├── src/
│   ├── Bootstrapper/
│   │   └── BaseProject.API/                  # Entry point, middleware pipeline, DI composition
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
│       ├── BaseProject.SharedKernel/         # Base entities, Result pattern, interfaces
│       └── BaseProject.Infrastructure/       # Auth, caching, DB, middleware, outbox, etc.
├── tests/
│   ├── BaseProject.UnitTests/
│   ├── BaseProject.IntegrationTests/         # Testcontainers-based integration tests
│   └── BaseProject.ArchitectureTests/        # NetArchTest-based architecture validation
├── infra/
│   ├── db/init.sql                           # PostgreSQL initialization script
│   ├── keycloak/realm-export.json            # Keycloak realm configuration
│   └── scripts/                              # Build scripts
├── docs/
│   ├── technical-documentation.md           # In-depth technical reference
│   └── module-guide.md                      # Step-by-step guide for adding new modules
├── docker-compose.yml                        # Development environment
└── docker-compose.prod.yml                   # Production deployment
```

---

## 🚀 Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Docker](https://www.docker.com/) & Docker Compose

### 1. Clone the Repository

```bash
git clone https://github.com/umithavare/core-modulith-project.git
cd core-modulith-project
```

### 2. Configure Environment

```bash
cp .env.example .env
# Edit .env if you need to change default credentials
```

### 3. Start Infrastructure Services

```bash
docker-compose up -d
```

This starts the following services:

| Service | URL |
|---------|-----|
| PostgreSQL | `localhost:5432` |
| Keycloak | [http://localhost:8080](http://localhost:8080) |
| Redis | `localhost:6379` |
| RabbitMQ Management | [http://localhost:15672](http://localhost:15672) |
| Elasticsearch | [http://localhost:9200](http://localhost:9200) |
| Kibana | [http://localhost:5601](http://localhost:5601) |
| MinIO Console | [http://localhost:9001](http://localhost:9001) |
| API | [http://localhost:5000](http://localhost:5000) |

### 4. Run the API

```bash
dotnet run --project src/Bootstrapper/BaseProject.API
```

Database migrations are applied automatically on startup.

---

## 🧪 Running Tests

```bash
# Unit tests
dotnet test tests/BaseProject.UnitTests

# Architecture tests
dotnet test tests/BaseProject.ArchitectureTests

# Integration tests (requires Docker)
dotnet test tests/BaseProject.IntegrationTests
```

---

## 🧩 Adding a New Module

See **[docs/module-guide.md](docs/module-guide.md)** for the complete step-by-step guide.

A new module requires 4 projects under `src/Modules/YourModule/`:

```
BaseProject.YourModule.Domain/
BaseProject.YourModule.Application/
BaseProject.YourModule.Infrastructure/
BaseProject.YourModule.Endpoints/
```

Each module:
- Gets its own **PostgreSQL schema**
- Has its own **EF Core DbContext** and migration history
- Registers itself via `IModuleInitializer` / `RegisterModule<T>()`
- Is completely isolated — cannot depend on other modules' internals

---

## 🛠️ Technology Stack

| Component | Technology | Version |
|-----------|-----------|---------|
| Runtime | .NET | 10.0 |
| Language | C# | 13 |
| ORM | EF Core + Npgsql | 10.0.0-preview |
| Database | PostgreSQL | 17 |
| Auth | Keycloak (JWT Bearer) | 25.0 |
| CQRS/Mediator | MediatR | 12.4.1 |
| Validation | FluentValidation | 11.11.0 |
| Caching | StackExchange.Redis | 2.8.16 |
| Messaging | MassTransit + RabbitMQ | 8.3.6 |
| Object Storage | MinIO | 6.0.4 |
| Logging | Serilog + Elasticsearch | 9.0.0 |
| Resilience | Microsoft.Extensions.Http.Resilience | 9.5.0 |
| Rate Limiting | AspNetCoreRateLimit | 5.0.0 |
| Mapping | Mapster | 10.0.0 |
| Testing | xUnit + FluentAssertions + Moq + Testcontainers | — |

---

## 📚 Documentation

| Document | Description |
|----------|-------------|
| [Technical Documentation](docs/technical-documentation.md) | Deep-dive into all shared infrastructure features |
| [Module Guide](docs/module-guide.md) | How to create a new module from scratch |

---

## 📄 License

This project is licensed under the terms in the [LICENSE](LICENSE) file.
