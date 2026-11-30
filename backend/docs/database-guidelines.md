# Database Guidelines

## Purpose

This document defines the database architecture, modeling standards, migration strategy, naming conventions, and maintenance practices for the Smart & Sustainable Manufacturing Platform.

The objective is to ensure a scalable, maintainable, secure, and consistent PostgreSQL database across all environments.

---

# Database Technology

| Component | Technology |
|------------|------------|
| Database Engine | PostgreSQL |
| ORM | Entity Framework Core |
| Database Provider | Npgsql |
| Migration Framework | Entity Framework Core Migrations |
| Design-Time Context Creation | Startup-project configuration |
| Application Framework | ASP.NET Core |

---

# Database Environment Strategy

`ApplicationDbContext` currently maps the EF Core model to the `dev` schema.
Environment-specific schema selection is not implemented. Do not apply the
committed migrations to staging or production until that strategy and
migration-history placement have been implemented and verified against a
staging database.

The `__EFMigrationsHistory` table's schema depends on the connection's
PostgreSQL `search_path`. A no-connect migration listing validates source
discovery only; it cannot confirm applied migration status.

---

# Design Principles

The database design must be:

- Consistent
- Maintainable
- Explicitly version controlled
- Environment independent
- Secure by default
- Performance conscious
- Easy to understand
- Evolvable through migrations

---

# Database Architecture

```text
Controllers
       ↓
Services
       ↓
Entity Framework Core
       ↓
PostgreSQL
```

Responsibilities:

| Layer | Responsibility |
|---------|--------------|
| PostgreSQL | Data storage |
| Entity Framework Core | Object-relational mapping |
| EF Core Migrations | Schema versioning |
| Service Layer | Business logic |
| Controllers | API endpoints |

---

# Schema Management

`ApplicationDbContext` currently owns the fixed `dev` schema mapping. Services
and middleware must not select schemas or alter migration-history behavior.
Environment-specific schema configuration is future work, not a current
capability.

---

# Entity Framework Standards

## DbContext Responsibilities

DbContext should:

- Define DbSets
- Configure default schema
- Apply configurations
- Configure enum conversions

DbContext should not:

- Contain business logic
- Contain validation logic
- Execute application workflows
- Implement service logic

Example:

```csharp
modelBuilder.ApplyConfigurationsFromAssembly(
    typeof(ApplicationDbContext).Assembly);
```

---

## Entity Configuration Standards

All entities must use dedicated configuration classes.

Structure:

```text
Data/
├── Configurations/
│
├── UserConfiguration.cs
├── RoleConfiguration.cs
├── IndustryConfiguration.cs
├── PlantConfiguration.cs
```

Configuration classes must define:

- Relationships
- Constraints
- Indexes
- Length restrictions
- Delete behaviors
- Table mappings

Do not place entity-specific configuration directly inside DbContext.

Use:

```csharp
IEntityTypeConfiguration<TEntity>
```

---

## Design-Time DbContext

The current solution does not implement an
`IDesignTimeDbContextFactory<ApplicationDbContext>`. EF Core tooling creates
the context through the startup project, so a design-time command needs a
non-empty PostgreSQL connection string and a valid JWT signing key. Use a CLI
version matching the EF Core runtime packages in `backend.csproj`.

`dotnet ef migrations list --no-connect` validates migration discovery only;
it does not establish database connectivity or report applied migration status.

---

# Migration Strategy

Entity Framework Core Migrations are the authoritative mechanism for schema changes.

Every schema change must be represented by a migration.

---

## Migration Commands

Create Migration

```bash
dotnet ef migrations add <MigrationName>
```

List Migrations

```bash
dotnet ef migrations list
```

Apply Migration

```bash
dotnet ef database update
```

Generate SQL Script

```bash
dotnet ef migrations script
```

Rollback

```bash
dotnet ef database update <MigrationName>
```

---

## Migration Rules

### Always

- Create a migration for every schema change.
- Keep migrations focused on one logical change.
- Review generated SQL.
- Test migrations against the Development schema.
- Commit the migration source, designer file, and model snapshot together.

### Never

- Edit an already applied migration.
- Delete migration history.
- Mix unrelated schema changes.
- Apply migrations directly to Production without review.
- Generate, rewrite, or apply migrations as part of a folder-only refactor.

---

# Naming Conventions

Consistency is mandatory.

---

## Tables

Use PascalCase plural names.

### Good

```text
Users
Roles
Industries
Plants
WasteInventories
```

### Bad

```text
user
tbl_users
industry_master
user_table
```

---

## Columns

Use PascalCase.

### Good

```text
Id
IndustryId
CreatedAt
UpdatedAt
Email
```

### Bad

```text
industry_id
created_at
EMAIL
```

---

## Foreign Keys

Use:

```text
<EntityName>Id
```

Examples:

```text
IndustryId
UserId
PlantId
RoleId
```

---

## Junction Tables

Use combined entity names.

Examples:

```text
UserRoles
FavoriteListings
```

---

# Primary Key Standards

All entities must use GUID identifiers.

Example:

```csharp
public Guid Id { get; set; }
```

Database type:

```sql
uuid
```

---

# Audit Standards

Unless explicitly exempted, entities should contain:

```text
CreatedAt
UpdatedAt
IsDeleted
```

Optional:

```text
CreatedByUserId
UpdatedByUserId
DeletedAt
```

Recommended:

```sql
CreatedAt TIMESTAMPTZ NOT NULL
UpdatedAt TIMESTAMPTZ NULL
IsDeleted BOOLEAN NOT NULL
```

---

# Enum Standards

Application enums must be stored as strings.

Example:

```csharp
builder.Properties<TransactionStatus>()
       .HaveConversion<string>();
```

Database value:

```text
Completed
```

Not:

```text
2
```

This improves readability and reporting.

---

# Data Type Standards

| Purpose | Type |
|----------|---------|
| Identifier | UUID |
| Short Text | VARCHAR |
| Long Text | TEXT |
| Boolean | BOOLEAN |
| Date | DATE |
| Timestamp | TIMESTAMPTZ |
| Decimal Values | NUMERIC |
| JSON Data | JSONB |

---

## Recommended Lengths

| Field | Length |
|---------|---------|
| First Name | 100 |
| Last Name | 100 |
| Email | 255 |
| Phone | 20 |
| GSTIN | 15 |
| CIN | 21 |
| URL | 2048 |
| Password Hash | 500 |

---

# Constraints

Constraints are mandatory wherever applicable.

---

## Primary Keys

```sql
PRIMARY KEY
```

---

## Foreign Keys

```sql
FOREIGN KEY
```

---

## Unique Constraints

Business identifiers must be unique.

Examples:

```text
User.Email
Role.Name
Industry.GSTIN
Industry.CIN
Industry.RegistrationId
Plant.PlantCode
```

Example:

```csharp
builder.HasIndex(x => x.Email)
       .IsUnique();
```

---

## Not Null Constraints

Use whenever a value is mandatory.

Example:

```sql
Name VARCHAR(100) NOT NULL
```

---

# Indexing Guidelines

Add indexes for:

- Foreign keys
- Unique business identifiers
- Search fields
- Frequently filtered columns
- Frequently sorted columns

Examples:

```text
Email
GSTIN
IndustryId
PlantId
CreatedAt
Status
```

---

## Avoid

Avoid indexes on:

- Very small tables
- Rarely queried columns
- Large free-form text columns

---

# Soft Delete Strategy

Entities with historical value should use soft deletion.

Recommended fields:

```sql
IsDeleted BOOLEAN NOT NULL DEFAULT FALSE
DeletedAt TIMESTAMPTZ NULL
```

Soft-deleted records should be excluded from application queries by default.

---

# Seed Data Standards

Seed only reference data.

Allowed examples:

```text
Roles
Units
Waste Categories
Industry Sectors
Notification Types
```

Do not put the following in schema migrations or ordinary reference-data seed
scripts:

```text
Users
Environment-specific data
Developer-specific data
Test accounts
```

The repository has two explicit development initialization commands outside
migrations and API startup:

- `dotnet run --project .\backend\backend.csproj -- seed-identity` creates the
  built-in roles and two initial accounts with generated passwords. Passwords
  are printed only when accounts are first created.
- `.\backend\scripts\seed-mock-data.ps1` creates connected demo business data
  and six demo accounts. It is restricted by documented procedure to
  authorized development/test databases, and it generates and prints new demo
  passwords on every run.

Treat generated credentials as secrets. Do not run the mock-data workflow
against shared or production databases. See the [backend setup guide](setup.md)
for the guarded command and migration sequence.

---

# Repository and Query Guidelines

All database access must be asynchronous.

Preferred:

```csharp
await _context.Users
    .AsNoTracking()
    .ToListAsync();
```

Use:

- Pagination
- Filtering
- Projections
- AsNoTracking for read-only queries

Avoid:

```csharp
context.Users.ToList();
```

for large datasets.

---

# Transaction Guidelines

Use database transactions when multiple related operations must either succeed together or fail together.

Example:

```csharp
await using var transaction =
    await _context.Database.BeginTransactionAsync();

try
{
    await transaction.CommitAsync();
}
catch
{
    await transaction.RollbackAsync();
    throw;
}
```

---

# Security Guidelines

Never store:

- Plain text passwords
- API secrets
- Connection strings
- Authentication tokens in clear text

Passwords must be stored using approved hashing algorithms.

Approved examples:

```text
PBKDF2
Argon2
ASP.NET Identity Password Hasher
```

---

# Backup and Recovery

Production environments must support:

- Automated backups
- Point-in-time recovery
- Recovery testing
- Rollback procedures
- Disaster recovery validation

---

# Common Anti-Patterns

Avoid:

### Table Prefixes

```text
tbl_users
tbl_roles
```

### Generic Column Names

```text
Value
Info
Data
```

### Missing Constraints

```text
Storing Id values without FK constraints
```

### Business Logic in DbContext

```text
Validation
Workflows
Service orchestration
```

### Editing Applied Migrations

```text
Modifying an already deployed migration
```

### Unreviewed Schema Strategy Changes

Do not introduce a second schema selection path in services, middleware, or
deployment scripts. Any future environment-specific schema strategy must
include reviewed migration-history handling and staging validation.

---

# Definition of Done

A database change is complete when:

- Entity updated
- Entity configuration updated
- Migration generated
- Migration reviewed
- SQL script reviewed
- Migration tested against Development schema
- Constraints validated
- Required indexes created
- Build succeeds
- Application starts successfully
- Documentation updated where necessary

---

# Related Documentation

- README.md
- docs/setup.md
- docs/architecture.md
- docs/contribution.md
- docs/coding-standards.md
- docs/api-guidelines.md
- docs/branching-strategy.md
