# Architecture

## Purpose

This document defines the architectural principles, system structure, component responsibilities, design patterns, and technology decisions used by the Smart & Sustainable Manufacturing Platform backend.

The objectives are:

- Clear separation of concerns
- Consistent development practices
- High maintainability
- Scalability
- Testability
- Operational reliability
- Environment-independent deployment

---

# Architecture Overview

The backend follows a layered architecture built on ASP.NET Core, Entity Framework Core, and PostgreSQL.

Each layer owns a specific responsibility and communicates only with adjacent layers.

```text
Client Applications
        │
        ▼
ASP.NET Core APIs
        │
        ▼
Application Services
        │
        ▼
Entity Framework Core
        │
        ▼
PostgreSQL
```

Database schema management is performed using Entity Framework Core Migrations.

---

# Architectural Principles

## Separation of Concerns

Each layer must have a single responsibility.

| Layer | Responsibility |
|---------|---------------|
| Controllers | HTTP endpoints |
| DTOs | API contracts |
| Services | Business rules and workflows |
| DbContext | Persistence orchestration |
| Entity Configurations | Database mapping |
| Migrations | Schema evolution |
| Middleware | Cross-cutting concerns |

---

## Dependency Inversion

Business logic must depend on abstractions rather than implementation details.

Dependencies should be injected through ASP.NET Core Dependency Injection.

Example:

```csharp
public class IndustryService : IIndustryService
{
    private readonly ApplicationDbContext _dbContext;

    public IndustryService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }
}
```

---

## Single Responsibility Principle

Each class should have a single reason to change.

### Good

```text
IndustryController
IndustryService
UserConfiguration
ApplicationDbContext
```

### Bad

```text
IndustryManager
```

A single class must not simultaneously manage:

- API routing
- Business logic
- Validation
- Database access
- Logging

---

## API-First Design

New functionality should follow:

```text
Business Requirement
        ↓
API Contract
        ↓
DTO Design
        ↓
Swagger Definition
        ↓
Implementation
```

API contracts should be designed before implementation.

---

# High-Level Architecture

```text
┌──────────────────────────┐
│     Client Applications  │
│                          │
│ Web / Mobile / Portal    │
└────────────┬─────────────┘
             │
             ▼
┌──────────────────────────┐
│ ASP.NET Core REST APIs   │
│ Controllers              │
└────────────┬─────────────┘
             │
             ▼
┌──────────────────────────┐
│ Application Services     │
│ Business Logic           │
└────────────┬─────────────┘
             │
             ▼
┌──────────────────────────┐
│ Entity Framework Core    │
│ DbContext                │
└────────────┬─────────────┘
             │
             ▼
┌──────────────────────────┐
│ PostgreSQL               │
└──────────────────────────┘
```

---

# Solution Structure

```text
backend/
│
├── Configuration/
│   ├── DatabaseSettings.cs
│
├── Controllers/
│   └── V1/
│
├── Data/
│   └── ApplicationDbContext.cs      # shared EF Core unit of work/model root
│
├── Modules/
│   ├── Identity/
│   ├── Registration/
│   ├── MasterData/
│   ├── Industry/
│   ├── Plant/
│   ├── Waste/
│   ├── Marketplace/
│   ├── Exchange/
│   ├── Transactions/
│   ├── Compliance/
│   ├── Government/
│   ├── Notifications/
│   └── Audit/
│       # module-owned entities, contracts, mappings, and services
│
├── DTOs/                            # shared and legacy API contracts
├── Services/                        # shared infrastructure and remaining cross-cutting services
├── Middleware/
│
├── Migrations/
│
├── appsettings.json
├── appsettings.Development.json
│
├── Program.cs
│
└── backend.csproj
```

`Modules/` is a logical ownership layout, not a runtime boundary. The API
uses one DI container and one `ApplicationDbContext`. Entity configurations
are discovered from the backend assembly, while EF Core migrations and the
model snapshot remain under `Migrations/`. Folder moves must preserve
namespaces, mappings, DbSet access, route contracts, and transaction
boundaries. The current ownership map and cross-module invariants are in
[`cross-module-dependency-register.md`](cross-module-dependency-register.md).

---

# Controller Layer

## Responsibilities

Controllers are responsible for:

- Handling HTTP requests
- Validating route and query parameters
- Calling services
- Returning HTTP responses
- Producing API contracts

Controllers must not:

- Contain business logic
- Access DbContext directly
- Execute SQL
- Perform complex workflows

---

## Flow

```text
Request
    ↓
Controller
    ↓
Service
```

---

# Service Layer

## Responsibilities

Services implement business behavior.

Examples:

- User onboarding
- Industry registration
- Marketplace workflows
- Compliance processing
- Notification orchestration

Services may:

- Access DbContext
- Coordinate multiple entities
- Perform validation
- Execute transactions

Services must not:

- Return IActionResult
- Depend on HTTP context
- Contain API routing logic

---

## Flow

```text
Controller
     ↓
Service
     ↓
DbContext
```

---

# DTO Layer

## Responsibilities

DTOs define external API contracts.

Examples:

```text
CreateIndustryRequest
IndustryResponse
PagedIndustryResponse
```

DTOs should:

- Represent API contracts
- Shield clients from domain changes
- Support versioning

DTOs must never be persisted.

---

# Model Layer

## Responsibilities

Models represent domain and persistence entities.

Examples:

```text
User
Role
Industry
Plant
WasteInventory
MarketplaceListing
```

Models should not be returned directly from APIs.

Always map entities to DTOs.

---

# Data Access Architecture

## ApplicationDbContext

ApplicationDbContext serves as:
- Unit of Work
- Entity Framework entry point
- Schema configuration root

Responsibilities:

- DbSets
- Default schema selection
- Enum conversions
- Entity configuration discovery

Example:

```csharp
modelBuilder.ApplyConfigurationsFromAssembly(
    typeof(ApplicationDbContext).Assembly);
```

---

## Entity Configurations

All entity mappings must be implemented through:

```csharp
IEntityTypeConfiguration<TEntity>
```

Examples:

```text
UserConfiguration
RoleConfiguration
IndustryConfiguration
PlantConfiguration
```

Responsibilities:

- Table mappings
- Relationships
- Constraints
- Indexes
- Length limits
- Delete behaviors

Entity-specific database rules must not be placed directly in DbContext.

---

## Design-Time Context Creation

The current solution does not implement an `IDesignTimeDbContextFactory`.
EF Core tooling creates the context through the startup project, so design-time
commands require a configured PostgreSQL connection string and a valid JWT
signing key. Use an EF Core tool version matching the project's EF runtime.

`migrations list --no-connect` verifies migration discovery only; it does not
show which migrations an environment has applied and does not validate a live
database connection.

---

# Database Architecture

## PostgreSQL Strategy

The current EF Core model maps to the `dev` PostgreSQL schema through
`ApplicationDbContext`. Environment-specific schema selection is not
implemented. Do not apply the committed migrations to staging or production
until that strategy and its migration-history handling have been implemented
and verified against a staging database.

---

## Environment Mapping

| Environment | Current schema support |
|-------------|------------------------|
| Development | `dev` |
| Staging | Not implemented |
| Production | Not implemented |

---

## Migration History

The migration-history table's schema depends on the PostgreSQL connection's
`search_path`. Verify that placement in an approved environment before applying
migrations; `migrations list --no-connect` cannot establish applied status.

---

# Configuration Architecture

## Purpose

Configuration should be strongly typed and centralized.

Configuration sources:

```text
appsettings.json
appsettings.Development.json
Environment Variables
```

---

# Middleware Architecture

## Responsibilities

Middleware handles cross-cutting concerns.

Examples:

```text
Exception Middleware
Correlation Middleware
Request Logging Middleware
```

---

## Request Pipeline

```text
Request
    ↓
Correlation Middleware
    ↓
Logging Middleware
    ↓
Authentication
    ↓
Authorization
    ↓
Controller
    ↓
Response
```

---

# Authentication Architecture

The platform uses:

```text
JWT Bearer Authentication
```

Responsibilities:

- Authentication
- Claims generation
- Authorization
- Identity propagation

Authorization is role-based. The supported authentication roles are
`SUPER_ADMIN`, `GOVERNMENT_USER`, and `INDUSTRY_ADMIN`. The role constants and
supported-role check live in `Modules/Identity/AuthRoles.cs`; policies are
registered in `Configuration/AuthenticationConfiguration.cs`. Custom role
records can be managed by a super admin, but user administration and login only
accept the three supported authentication roles. See the
[backend README](../README.md) for the role access summary and seed commands.

---

# API Versioning

Current version:

```text
v1
```

Structure:

```text
Controllers/
└── V1/
```

Example:

```text
/api/v1/industries
```

Future versions:

```text
Controllers/
├── V1/
└── V2/
```

Versioning allows API evolution without breaking existing consumers.

---

# Migration Strategy

Entity Framework Core Migrations are the authoritative schema management mechanism.

---

## Create Migration

```bash
dotnet ef migrations add <MigrationName>
```

---

## Generate SQL

```bash
dotnet ef migrations script
```

---

## Apply Migration

```bash
dotnet ef database update
```

---

## List Migrations

```bash
dotnet ef migrations list
```

---

## Rollback

```bash
dotnet ef database update <MigrationName>
```

---

## Migration Rules

Always:

- Create migrations for schema changes
- Review generated SQL
- Test migrations against Development schema
- Commit the migration source, designer file, and model snapshot together

Never:

- Modify applied migrations
- Delete migration history
- Mix unrelated changes in a single migration
- Generate, rewrite, or apply migrations as part of a folder-only refactor

---

# Response Architecture

API responses should be standardized.

## Success Responses

Use:

```text
ApiResponse<T>
PagedResponse<T>
```

---

## Error Responses

Use:

```text
ProblemDetails
ValidationProblemDetails
```

---

# Observability Architecture

The platform standardizes:

- Structured logging
- Correlation IDs
- Health checks
- Exception tracking

---

## Correlation Flow

```text
Request
    ↓
Correlation Id Created
    ↓
Logging
    ↓
Business Processing
    ↓
Response
```

Header:

```http
X-Correlation-Id
```

---

# Health Monitoring

Required endpoint:

```http
GET /health
```

Checks:

- PostgreSQL connectivity
- Application startup readiness
- Critical dependency health

Purpose:

- Monitoring
- Deployment validation
- Production diagnostics

---

# Request Lifecycle

```text
Client Request
      ↓
Routing
      ↓
Middleware
      ↓
Authentication
      ↓
Authorization
      ↓
Controller
      ↓
Service
      ↓
DbContext
      ↓
PostgreSQL
      ↓
DbContext
      ↓
Service
      ↓
Controller
      ↓
Response
```

---

# Technology Stack

| Component | Technology |
|------------|------------|
| Framework | ASP.NET Core |
| Runtime | .NET 11 |
| Database | PostgreSQL |
| ORM | Entity Framework Core |
| Migration Framework | EF Core Migrations |
| Database Provider | Npgsql |
| API Documentation | Swagger / OpenAPI |
| Authentication | JWT Bearer |
| Dependency Injection | ASP.NET Core DI |
| Logging | ILogger |
| Configuration | Options Pattern |
| Health Checks | ASP.NET Health Checks |

---

# Architectural Decision Summary

| Area | Decision |
|--------|----------|
| Architecture Style | Layered Architecture |
| API Style | REST |
| Runtime | .NET 11 |
| Database | PostgreSQL |
| Environment Strategy | `dev` schema currently implemented |
| Schema Selection | Fixed by `ApplicationDbContext` |
| ORM | Entity Framework Core |
| Migrations | EF Core Migrations |
| Entity Mapping | IEntityTypeConfiguration |
| Design-Time Support | Startup-project configuration |
| Authentication | JWT Bearer |
| Authorization | Role-Based Access Control |
| Error Handling | Middleware + ProblemDetails |
| API Documentation | Swagger/OpenAPI |
| Observability | Logging + Correlation + Health Checks |

---

# Related Documentation

- README.md
- docs/setup.md
- docs/contribution.md
- docs/coding-standards.md
- docs/api-guidelines.md
- docs/database-guidelines.md
- docs/branching-strategy.md
