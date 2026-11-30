# Coding Standards

## Purpose

This document defines the coding standards, architectural conventions, and development practices for the Smart & Sustainable Manufacturing Platform backend.

The objectives are:

- Consistency
- Maintainability
- Readability
- Scalability
- Testability
- Security
- Long-term sustainability

Code is written once but maintained many times. Always favor clarity and simplicity over clever implementations.

---

# General Principles

Always prioritize:

- Readability
- Simplicity
- Maintainability
- Consistency
- Testability
- Security

Preferred:

```csharp
var industry = await _dbContext.Industries
    .FirstOrDefaultAsync(x => x.Id == id);
```

Avoid:

```csharp
var result = await _dbContext.Industries
    .Where(x => x.Id == id)
    .Select(x => x)
    .FirstOrDefaultAsync();
```

Use the simplest implementation that clearly communicates intent.

---

# Architecture Principles

The application follows a layered architecture.

```text
Controller
    ↓
DTO
    ↓
Service
    ↓
Entity Framework Core
    ↓
PostgreSQL
```

Responsibilities must remain separated.

---

## Separation of Concerns

Each layer owns a specific responsibility.

| Layer | Responsibility |
|---------|---------------|
| Controllers | HTTP endpoints |
| DTOs | API contracts |
| Services | Business logic |
| DbContext | Persistence orchestration |
| Entity Configurations | Database mappings |
| Middleware | Cross-cutting concerns |
| Migrations | Schema evolution |

---

## Single Responsibility Principle

Each class should have one reason to change.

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

Avoid classes that perform:

- Routing
- Validation
- Business logic
- Persistence
- Logging

simultaneously.

---

## Dependency Injection

Use constructor injection.

### Good

```csharp
public sealed class IndustryService
{
    private readonly ApplicationDbContext _dbContext;

    public IndustryService(
        ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }
}
```

### Bad

```csharp
var context =
    new ApplicationDbContext();
```

Never manually instantiate:

- DbContext
- Services
- Middleware

---

# Project Structure

```text
Controllers/
Configuration/
Data/
Modules/
DTOs/                         # shared and legacy API contracts
Middleware/
Services/                     # shared infrastructure and cross-cutting services
Migrations/
```

Each folder should have a single responsibility.

---

# Naming Conventions

## Classes

Use PascalCase.

### Good

```csharp
IndustryService

ApplicationDbContext

UserController

UserConfiguration
```

### Bad

```csharp
industryService

industry_service

industryservice
```

---

## Interfaces

Prefix interfaces with `I`.

### Good

```csharp
IIndustryService

IUserService
```

### Bad

```csharp
IndustryServiceInterface

IndustryInterface
```

---

## Methods

Use PascalCase.

Method names should describe behavior.

### Good

```csharp
GetIndustryByIdAsync()

CreateWasteListingAsync()

DeleteUserAsync()

GenerateReportAsync()
```

### Bad

```csharp
DoSomething()

Execute()

Process()
```

---

## Variables

Use camelCase.

### Good

```csharp
industryName

wasteInventory

connectionString
```

### Bad

```csharp
IndustryName

industry_name

INDUSTRYNAME
```

---

## Constants

Use PascalCase.

### Good

```csharp
public const int MaxPageSize = 100;
```

---

## Files

File names must match class names.

### Examples

```text
Industry.cs

IndustryService.cs

IndustryController.cs

IndustryConfiguration.cs
```

---

# Controller Standards

Controllers exist only to expose HTTP endpoints.

Controllers should:

- Accept requests
- Validate request models
- Call services
- Return responses
- Return appropriate status codes

Controllers should not:

- Contain business logic
- Access DbContext directly
- Execute SQL
- Perform workflows

---

## Good

```csharp
[HttpGet("{id:guid}")]
public async Task<IActionResult> GetById(Guid id)
{
    var industry =
        await _industryService.GetByIdAsync(id);

    return Ok(industry);
}
```

---

## Bad

```csharp
[HttpGet("{id}")]
public async Task<IActionResult> GetById(Guid id)
{
    var industry =
        await _dbContext.Industries
            .FirstOrDefaultAsync(x => x.Id == id);

    return Ok(industry);
}
```

---

# Service Standards

Services contain business logic.

Services should:

- Implement business rules
- Coordinate workflows
- Manage transactions
- Interact with DbContext
- Perform domain validation

Services should not:

- Return IActionResult
- Access HttpContext directly
- Know API routes

---

## Good

```csharp
public async Task<Guid> CreateIndustryAsync(
    CreateIndustryRequest request)
{
    if (string.IsNullOrWhiteSpace(request.CompanyName))
    {
        throw new ValidationException(
            "Company name is required.");
    }

    var industry =
        new Industry();

    _dbContext.Industries.Add(industry);

    await _dbContext.SaveChangesAsync();

    return industry.Id;
}
```

---

# DTO Standards

DTOs define external contracts.

All API requests and responses must use DTOs.

Do not expose entity models directly.

---

## Request DTO

```csharp
public sealed class CreateIndustryRequest
{
    public string CompanyName { get; set; } =
        string.Empty;
}
```

---

## Response DTO

```csharp
public sealed class IndustryResponse
{
    public Guid Id { get; set; }

    public string CompanyName { get; set; } =
        string.Empty;
}
```

---

# Entity Standards

Entities represent persisted domain models.

Location:

```text
Models/
```

Entities should:

- Represent business concepts
- Contain persistence state
- Contain navigation properties

Entities should not:

- Contain API concerns
- Contain HTTP logic
- Contain service orchestration

---

## Example

```csharp
public sealed class Industry
{
    public Guid Id { get; set; }

    public string CompanyName { get; set; } =
        string.Empty;

    public DateTime CreatedAt { get; set; }

    public bool IsDeleted { get; set; }
}
```

---

# Entity Configuration Standards

All Entity Framework mappings must be implemented using:

```csharp
IEntityTypeConfiguration<TEntity>
```

Location:

```text
Data/
└── Configurations/
```

Examples:

```text
UserConfiguration.cs

RoleConfiguration.cs

IndustryConfiguration.cs

PlantConfiguration.cs
```

Entity configuration should define:

- Relationships
- Foreign keys
- Constraints
- Indexes
- Length restrictions
- Unique constraints
- Delete behavior

---

## Good

```csharp
public sealed class UserConfiguration
    : IEntityTypeConfiguration<User>
{
    public void Configure(
        EntityTypeBuilder<User> builder)
    {
        builder.Property(x => x.Email)
            .HasMaxLength(255)
            .IsRequired();

        builder.HasIndex(x => x.Email)
            .IsUnique();
    }
}
```

---

## Bad

```csharp
protected override void OnModelCreating(
    ModelBuilder modelBuilder)
{
    // hundreds of lines of entity configuration
}
```

Keep DbContext clean.

---

# DbContext Standards

ApplicationDbContext is responsible for:

- DbSets
- Schema selection
- Configuration registration
- Global model conventions

Example:

```csharp
modelBuilder.ApplyConfigurationsFromAssembly(
    typeof(ApplicationDbContext).Assembly);
```

ApplicationDbContext should not contain:

- Business logic
- Validation logic
- API concerns

---

# Async Programming Standards

Database operations must use asynchronous APIs.

---

## Good

```csharp
await _dbContext.Industries
    .ToListAsync();
```

---

## Bad

```csharp
_dbContext.Industries
    .ToList();
```

---

## Bad

```csharp
_repository.GetByIdAsync(id)
    .Result;
```

---

## Bad

```csharp
_repository.GetByIdAsync(id)
    .Wait();
```

Never block asynchronous code.

---

# Error Handling Standards

Use centralized exception handling.

Exceptions should communicate clear intent.

---

## Good

```csharp
throw new ValidationException(
    "GSTIN is required.");
```

---

## Bad

```csharp
catch (Exception)
{
    return null;
}
```

Never swallow exceptions.

---

# Logging Standards

Use ILogger.

---

## Good

```csharp
_logger.LogInformation(
    "Industry {IndustryId} created.",
    industry.Id);
```

---

## Bad

```csharp
Console.WriteLine(
    "Industry created.");
```

Console output should only be used for local startup diagnostics.

---

# Configuration Standards

Application configuration belongs in:

```text
appsettings.json

appsettings.Development.json

Environment Variables
```

Never hardcode:

- Connection strings
- Passwords
- Secrets
- API keys
- Access tokens
- Environment-specific schema names

---

## Good

```csharp
builder.Configuration
    .GetConnectionString(
        "PostgresConnection");
```

---

## Bad

```csharp
var connectionString =
    "Host=localhost;Username=postgres;";
```

---

# Database Standards

PostgreSQL is the system of record.

Entity Framework Core is used for:

- Data access
- Change tracking
- Query generation
- Schema versioning through EF Core Migrations

---

## Schema Configuration

`ApplicationDbContext` currently targets the `dev` schema. Environment-specific
schema selection is not implemented, so code must not assume that staging or
production schemas are selected through configuration.

---

## Migration Standards

Migrations are stored in:

```text
Migrations/
```

Create migration:

```powershell
dotnet ef migrations add AddIndustryIndexes
```

Generate SQL:

```powershell
dotnet ef migrations script
```

Apply migration:

```powershell
dotnet ef database update
```

Rules:

- Create a migration for every schema change
- Keep migrations focused on one logical change
- Review generated SQL
- Test migrations only against an approved isolated environment
- Commit the migration source, designer file, and model snapshot together
- Never modify migrations already applied to shared environments
- Never generate or apply migrations for a folder-only refactor

---

# API Standards

Follow REST principles.

---

## Resource Naming

### Good

```text
/api/v1/industries

/api/v1/users

/api/v1/marketplace-listings
```

### Bad

```text
/api/v1/getIndustries

/api/v1/createUser

/api/v1/deleteIndustry
```

---

## HTTP Verbs

| Method | Purpose |
|----------|----------|
| GET | Read |
| POST | Create |
| PUT | Update |
| DELETE | Delete |

---

# Code Formatting

Follow standard .NET formatting.

Requirements:

- 4-space indentation
- One class per file
- One responsibility per class
- Meaningful method names
- Meaningful variable names
- File name matches class name

---

# Code Review Expectations

Before submitting a Pull Request verify:

- Solution builds successfully
- No new compiler warnings introduced
- No dead code committed
- No debug code committed
- No sensitive information committed
- New functionality follows documented architecture
- Entity configurations are added where required
- Migrations are generated and reviewed where applicable
- Documentation updated when required

---

# Definition of Good Code

Good code is:

- Readable
- Predictable
- Testable
- Maintainable
- Consistent
- Secure

Any contributor should be able to understand a piece of code without requiring explanation from the original author.

---

## Related Documentation

- `README.md`
- `docs/setup.md`
- `docs/architecture.md`
- `docs/contribution.md`
- `docs/api-guidelines.md`
- `docs/database-guidelines.md`
- `docs/branching-strategy.md`
