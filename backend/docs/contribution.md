# Contribution Guidelines

## Purpose

This document defines the contribution standards, development workflow, and code review expectations for the Smart & Sustainable Manufacturing Platform backend.

All contributors are expected to follow these guidelines to maintain code quality, consistency, and collaboration efficiency.

---

## Development Workflow

All development must be performed through feature branches.

Direct commits to shared branches are not permitted.

```text
main
   │
   ▼
Dev_API
   │
   ▼
personal/<developer>/<work-item>
   │
   ▼
Pull Request
   │
   ▼
Review
   │
   ▼
Dev_API
```

---

## Branch Naming Convention

### Format

```text
personal/<firstname>/<feature>-<type>
```

### Examples

```text
personal/aditya/user-management-feat

personal/aditya/industry-registration-feat

personal/aditya/waste-marketplace-feat

personal/aditya/login-validation-bug

personal/aditya/db-configuration-chore
```

### Branch Types

| Type | Description |
|--------|-------------|
| feat | New functionality |
| bug | Bug fixes |
| chore | Maintenance or configuration changes |
| docs | Documentation updates |
| refactor | Code structure improvements without behavior changes |
| test | Testing-related changes |

---

## Development Process

### Step 1

Create a branch from the latest development branch.

```powershell
git checkout Dev_API

git pull origin Dev_API

git checkout -b personal/aditya/industry-registration-feat
```

---

### Step 2

Implement the required changes.

---

### Step 3

Verify the application builds successfully.

```powershell
dotnet restore

dotnet build

dotnet run
```

---

### Step 4

Validate affected APIs using Swagger.

```text
http://localhost:5000/swagger
```

---

### Step 5

Commit changes using the standard commit format.

---

### Step 6

Push the branch.

```powershell
git push origin personal/aditya/industry-registration-feat
```

---

### Step 7

Create a Pull Request targeting:

```text
Dev_API
```

---

## Commit Message Convention

### Format

```text
<type>: <description>
```

### Examples

```text
feat: add industry registration api

feat: implement waste listing service

bug: resolve postgres connection issue

refactor: simplify service registration

docs: update setup guide

chore: configure ef core migrations
```

---

## Pull Request Requirements

A Pull Request must satisfy the following conditions before review.

### General

- Project builds successfully
- No compilation errors introduced
- No debugging code committed
- No unused files committed
- No commented-out legacy code

### Functionality

- Feature works as expected
- API endpoints tested
- Error handling implemented
- Input validation implemented

### Database

- Required EF Core migration added
- Migration tested locally
- Generated SQL reviewed where applicable
- No modification of previously applied migrations

### Documentation

- Documentation updated if behavior changed
- API documentation updated when necessary

### Configuration

- No secrets committed
- No passwords committed
- No local machine configurations committed

---

## Code Review Checklist

Reviewers should verify:

### Architecture

- Controller contains no business logic
- Business logic exists only in Services
- Database access exists only in the Data layer
- DTOs are used for API requests and responses

### Maintainability

- Code is readable
- Naming conventions are followed
- Methods are appropriately sized
- Duplicated code is avoided

### Security

- User input validated
- Sensitive information not exposed
- SQL injection risks avoided
- Configuration values externalized

### Error Handling

- Exceptions handled appropriately
- Meaningful error messages returned
- Logging implemented where needed

---

## Database Migration Standards

The project uses **Entity Framework Core Migrations** for database schema versioning.

### Migration Location

```text
Migrations/
```

### Create Migration

```powershell
dotnet ef migrations add <MigrationName>
```

Examples:

```powershell
dotnet ef migrations add <MigrationName>

dotnet ef migrations add AddUserIndexes

dotnet ef migrations add AddComplianceModule
```

### Generate SQL Script

```powershell
dotnet ef migrations script
```

### Apply Migration

```powershell
dotnet ef database update
```

### List Migrations

```powershell
dotnet ef migrations list
```

### Rules

#### Do

- Create a new EF Core migration for every schema change
- Keep migrations focused on a single logical change
- Test migrations only against an approved isolated environment
- Review generated SQL before merge
- Verify migrations against the approved target environment
- Commit the migration source, designer file, and model snapshot together

#### Do Not

- Modify migrations that have already been applied to shared environments
- Delete migration history records
- Combine unrelated schema changes into a single migration
- Manually modify generated migration files unless required and reviewed
- Generate or apply migrations as part of a folder-only refactor

---

## Coding Expectations

### Controllers

Controllers should:

- Accept requests
- Validate inputs
- Call services
- Return responses

Controllers should not:

- Access the database directly
- Contain business logic

---

### Services

Services should:

- Implement business rules
- Coordinate application workflows
- Enforce platform-specific validation
- Manage transactional operations when required

Services should not:

- Contain HTTP-specific logic
- Return IActionResult
- Access request/response objects directly

---

### Entity Framework

ApplicationDbContext should:

- Define DbSets
- Configure default schema
- Apply entity configurations
- Configure model conventions

Entity configuration should be implemented through:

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

Entity-specific constraints, indexes, and relationships should not be placed directly inside controllers or services.

---

### DTOs

Use DTOs for all external API contracts.

Avoid exposing entity models directly through APIs.

---

## Configuration Management

Configuration values must be stored in:

```text
appsettings.json
appsettings.Development.json
Environment Variables
```

Do not hardcode:

- Connection strings
- Passwords
- Secrets
- API keys
- Access tokens
- Environment-specific schema names

---

## Documentation Responsibilities

Update documentation whenever changes affect:

- Setup procedures
- Architecture
- API behavior
- Database structure
- Development workflow

Relevant documentation resides in:

```text
docs/
```

---

## Definition of Done

A work item is considered complete when:

- Development is complete
- Application builds successfully
- APIs have been tested
- EF Core migrations have been tested
- Generated migration script reviewed where applicable
- Pull Request has been reviewed
- Documentation has been updated
- Code has been merged into the target branch

---

## Related Documentation

- `docs/setup.md`
- `docs/architecture.md`
- `docs/coding-standards.md`
- `docs/api-guidelines.md`
- `docs/database-guidelines.md`
- `docs/branching-strategy.md`
