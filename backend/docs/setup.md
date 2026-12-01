# Setup Guide

## Purpose

This guide describes the steps required to set up and run the Smart & Sustainable Manufacturing backend locally.

---

## Prerequisites

Ensure the following software is installed:

| Software | Version |
|-----------|---------|
| .NET SDK | 11.x |
| PostgreSQL | 15+ |
| Git | Latest |
| Visual Studio Code / Visual Studio | Latest |

---

## Verify .NET SDK

If multiple .NET versions are installed, ensure .NET 11 is being used. The
following block supports the standard SDK installation location and an optional
`C:\dotnet` installation:

```powershell
$dotnetRoot = if (Test-Path "C:\dotnet\dotnet.exe") {
    "C:\dotnet"
}
else {
    "C:\Program Files\dotnet"
}

$env:Path = "$dotnetRoot;$env:Path"
```

Verify:

```powershell
dotnet --version
```

Expected: an 11.x SDK, such as:

```text
11.0.100
```

For copy-paste commands to restore, build, test, configure local secrets, run
the API, and inspect migrations, see
[local-development-commands.md](local-development-commands.md).

---

## Clone Repository

```powershell
git clone https://10.23.240.61/Oct_29_Pune/Oct_29_Smart_and_Sustainable_Manufacturing.git
cd Oct_29_Smart_and_Sustainable_Manufacturing
```

---

## Configure NuGet Proxy (TCS Network)

### Problem

Package installation may fail with:

```text
Unable to load the service index for source https://api.nuget.org/v3/index.json

The proxy tunnel request to proxy
http://gateway.zscalerthree.net:8800/

failed with status code '407'
```

### Root Cause

NuGet is unable to authenticate through the corporate proxy.

### Resolution

Configure the proxy:

```powershell
dotnet nuget config set http_proxy http://proxy.tcs.com:8080
```

Clear NuGet caches:

```powershell
dotnet nuget locals all --clear
```

Validate connectivity:

```powershell
dotnet restore --interactive
```

Expected:

```text
Restore complete
Build succeeded
```

---

## Install Dependencies

Restore project dependencies:

```powershell
dotnet restore .\backend\backend.csproj
```

Verify installed packages:

```powershell
dotnet list .\backend\backend.csproj package
```

Expected packages:

```text
Microsoft.EntityFrameworkCore
Microsoft.EntityFrameworkCore.Design
Npgsql.EntityFrameworkCore.PostgreSQL
Swashbuckle.AspNetCore
```

---

## Configure Local Secrets

The backend uses .NET User Secrets for sensitive local-development configuration.

Each developer must configure their own local values for:

- `ConnectionStrings:PostgresConnection`
- `Jwt:SigningKey`

Do not store PostgreSQL passwords, complete database connection strings, JWT signing keys, API keys, or other credentials in:

- `appsettings.json`
- `appsettings.Development.json`
- source code
- committed scripts or documentation

The `UserSecretsId` in `backend.csproj` is safe to commit. It identifies the local secrets store but does not contain any secret values.

### Initialize User Secrets

Run the following command from the repository root:

```powershell
dotnet user-secrets init `
    --project .\backend\backend.csproj
```

If the project already contains a `UserSecretsId`, the command may report that User Secrets have already been initialized. No further initialization is required.

### Configure the PostgreSQL Connection String

Store the complete local PostgreSQL connection string as a User Secret:

```powershell
dotnet user-secrets set `
    "ConnectionStrings:PostgresConnection" `
    "Host=localhost;Port=5432;Database=smart_manufacturing;Username=postgres;Password=YOUR_LOCAL_POSTGRES_PASSWORD;Include Error Detail=true" `
    --project .\backend\backend.csproj
```

Replace the following values with your local PostgreSQL configuration:

- `localhost`: PostgreSQL host
- `5432`: PostgreSQL port
- `smart_manufacturing`: local database name
- `postgres`: local database username
- `YOUR_LOCAL_POSTGRES_PASSWORD`: local PostgreSQL password

`Include Error Detail=true` is useful for local troubleshooting. Do not enable detailed database errors in production because they may expose sensitive database information.

### Generate and Configure the JWT Signing Key

Generate a cryptographically secure 64-byte JWT signing key:

```powershell
$keyBytes = New-Object byte[] 64
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()

try {
    $rng.GetBytes($keyBytes)
}
finally {
    $rng.Dispose()
}

$jwtKey = [System.Convert]::ToBase64String($keyBytes)
```

Store the generated key in User Secrets:

```powershell
dotnet user-secrets set `
    "Jwt:SigningKey" `
    "$jwtKey" `
    --project .\backend\backend.csproj
```

Do not print, share, or commit the generated signing key.

### Verify Local Secrets

Confirm that the required configuration keys exist:

```powershell
dotnet user-secrets list `
    --project .\backend\backend.csproj
```

The output should contain:

```text
ConnectionStrings:PostgresConnection
Jwt:SigningKey
```

The command displays secret values as well as names. Do not copy its output into logs, screenshots, issues, documentation, commits, or pull requests.

### How the Application Loads Local Secrets

The application reads the PostgreSQL connection string through the standard ASP.NET Core configuration system:

```csharp
builder.Configuration.GetConnectionString(
    "PostgresConnection");
```

When the application runs in the `Development` environment, `WebApplication.CreateBuilder(args)` automatically loads the User Secrets associated with `backend.csproj`.

No code should manually locate or read the User Secrets JSON file.

---

## Inspect or Change Database Schema

The repository already contains its migration history. Use an EF Core CLI version
that matches the EF Core packages in `backend.csproj` (currently 11.x):

```powershell
dotnet ef --version
```

List the committed migrations without connecting to a database:

```powershell
dotnet ef migrations list --no-connect `
    --project .\backend\backend.csproj `
    --startup-project .\backend\backend.csproj
```

Do not create a second `InitialCreate` migration. Generate a new migration only
for a reviewed model/schema change; review the migration source, designer file,
and model snapshot together:

```powershell
dotnet ef migrations add <MigrationName> `
    --project .\backend\backend.csproj `
    --startup-project .\backend\backend.csproj
```

Applying a migration changes a database. Run this only for an explicitly
approved environment after the generated SQL and backup/rollback plan have
been reviewed:

```powershell
dotnet ef database update `
    --project .\backend\backend.csproj `
    --startup-project .\backend\backend.csproj
```

### Initialize identity accounts

Migrations create tables and constraints but do not seed roles or accounts.
After applying migrations to a clean development database, the minimal
identity-only command creates the three built-in roles and initial platform
administrator and government accounts:

```powershell
dotnet run `
    --project .\backend\backend.csproj `
    -- seed-identity
```

Generated passwords are printed only for accounts created by that run. Save
them securely; rerunning the command reuses existing accounts and does not
change or reveal their passwords. This command does not create business demo
data. Use the guarded mock-data workflow below when a complete demo dataset is
needed.

---

## Seed Industry Mock Data

The repeatable mock-data command creates a connected demo dataset across the
business and reference tables for Sugar, Paper, Steel, and Cement. It includes
demo login accounts, marketplace/exchange/transaction workflows, compliance,
notifications, and registration-review examples. Security tokens and audit
history are deliberately not seeded. Records use `DEMO-` identifiers;
rerunning refreshes these records and resets their demo passwords without
duplicating them.

Run this only against an authorized development or test database that already
has the current migrations applied. The command does not apply migrations.
`ApplicationDbContext` currently uses the fixed `dev` schema; do not use this
against staging or production.
For an existing database, apply the
`FixComplianceReviewReviewerForeignKey` migration before seeding so compliance
reviews reference reviewers through `ReviewerUserId`.

From the repository root, set the connection string for the database you
intend to seed in the current PowerShell session. For an Aiven PostgreSQL
database, replace every placeholder below with the values for your authorized
development or test database:

```powershell
$env:ConnectionStrings__PostgresConnection = "Host=<AIVEN_HOST>;Port=<PORT>;Database=<DATABASE>;Username=<USERNAME>;Password=<ROTATED_DATABASE_PASSWORD>;SSL Mode=Require"

# Preview the target; this does not seed data.
.\backend\scripts\seed-mock-data.ps1 -WhatIf

# Seed after confirming the preview identifies the intended dev/test database.
.\backend\scripts\seed-mock-data.ps1
```

The script shows the target host and database and asks for confirmation before
writing. Keep the connection string private; do not commit it or paste it into
chat. The seeder generates a unique, cryptographically random password for
each of the six demo accounts and prints the email/password pairs after the
database save succeeds. Save the output securely; passwords are stored only as
hashes in the database and cannot be recovered later. Rerunning the seed resets
all six demo passwords and prints the newly generated values. The accounts are
`demo.admin`, `demo.government`, and
`demo.sugar`, `demo.paper`, `demo.steel`, and `demo.cement` at
`circuforge.example.invalid`. The supported roles are `SUPER_ADMIN`,
`GOVERNMENT_USER`, and `INDUSTRY_ADMIN`. Seeded document references are
metadata only; no document files are created.

---

## Run Application

Build the application from the repository root:

```powershell
dotnet build .\backend\backend.csproj
```

Set the ASP.NET Core environment to `Development` for the current PowerShell session:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
```

Run the backend:

```powershell
dotnet run `
    --project .\backend\backend.csproj
```

Expected output includes the address on which the backend is listening:

```text
Now listening on: http://localhost:5000
```

The actual HTTP or HTTPS port may differ depending on the project launch settings.

---

## Verify Application

### Swagger UI

Open:

```text
http://localhost:5000/
```

Expected result:

```text
Swagger UI loads successfully.
```

### Health Check

Open:

```text
http://localhost:5000/health
```

Expected response:

```text
Healthy
```

### Database Connectivity

Use an API operation that accesses the database, or apply the EF Core migrations, to verify database connectivity.

If the connection fails, verify the `ConnectionStrings:PostgresConnection` User Secret and confirm that PostgreSQL is running and accessible.

---

## Project Structure

```text
backend/
│
├── README.md
│
├── docs/
│   ├── architecture.md
│   ├── setup.md
│   ├── contribution.md
│   ├── coding-standards.md
│   ├── api-guidelines.md
│   ├── database-guidelines.md
│   └── branching-strategy.md
│
├── Configuration/
│   ├── DependencyInjection.cs
│   ├── AuthenticationConfiguration.cs
│   ├── ApiVersioningConfiguration.cs
│   ├── CorsConfiguration.cs
│   ├── DatabaseConfiguration.cs
│   ├── FileStorageConfiguration.cs
│   ├── ForwardedHeadersConfiguration.cs
│   ├── RateLimitingConfiguration.cs
│   └── SwaggerConfiguration.cs
│
├── Controllers/
│   └── V1/
│
├── Data/
│   ├── ApplicationDbContext.cs
│   └── Seed/
│       ├── IdentitySeeder.cs
│       ├── MockDataSeeder.cs
│       ├── MockDataSeeder.Demo.cs
│       └── DemoPasswordGenerator.cs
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
│
├── DTOs/
│   ├── Common/
│   └── shared and legacy API contracts
│
├── Middleware/
│
├── Migrations/
│
├── Services/
│   └── shared infrastructure and cross-cutting services
│
├── appsettings.json
├── appsettings.Development.json
├── program.cs
└── backend.csproj
```

---

## Troubleshooting

### .NET 11 SDK Not Detected

Verify:

```powershell
dotnet --version
```

If the output is not .NET 11:

```powershell
$dotnetRoot = if (Test-Path "C:\dotnet\dotnet.exe") {
    "C:\dotnet"
}
else {
    "C:\Program Files\dotnet"
}

$env:Path = "$dotnetRoot;$env:Path"
```

Verify again:

```powershell
dotnet --version
```

---

### NuGet Package Installation Fails

Reconfigure the proxy:

```powershell
dotnet nuget config set http_proxy http://proxy.tcs.com:8080
```

Clear caches:

```powershell
dotnet nuget locals all --clear
```

Retry:

```powershell
dotnet restore --interactive
```

---

### Entity Framework Tool Version Mismatch

Use an EF Core CLI version that matches the packages in `backend.csproj`
(currently 11.x). A mismatched global `dotnet-ef` can misreport migration
discovery or omit newer runtime capabilities. Verify the active version:

```powershell
dotnet ef --version
```

---

### Required User Secret Is Not Configured

If application startup reports that the PostgreSQL connection string or JWT signing key is not configured, list the secrets associated with the backend project:

```powershell
dotnet user-secrets list `
    --project .\backend\backend.csproj
```

Confirm that both of these keys exist:

```text
ConnectionStrings:PostgresConnection
Jwt:SigningKey
```

If the PostgreSQL connection string is missing, configure it again:

```powershell
dotnet user-secrets set `
    "ConnectionStrings:PostgresConnection" `
    "Host=localhost;Port=5432;Database=smart_manufacturing;Username=postgres;Password=YOUR_LOCAL_POSTGRES_PASSWORD;Include Error Detail=true" `
    --project .\backend\backend.csproj
```

If the JWT signing key is missing, generate and store a new key:

```powershell
$keyBytes = New-Object byte[] 64
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()

try {
    $rng.GetBytes($keyBytes)
}
finally {
    $rng.Dispose()
}

$jwtKey = [System.Convert]::ToBase64String($keyBytes)

dotnet user-secrets set `
    "Jwt:SigningKey" `
    "$jwtKey" `
    --project .\backend\backend.csproj
```

Make sure the application runs in the `Development` environment:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"

dotnet run `
    --project .\backend\backend.csproj
```

If User Secrets appear under `dotnet user-secrets list` but the application cannot read them, verify that the command and application reference the same `backend.csproj` and its committed `UserSecretsId`.

---

### PostgreSQL Connection Failure

Verify PostgreSQL is running.

Test connection:

```powershell
psql -U postgres
```

Verify database access:

```sql
SELECT version();
```

Check configured databases:

```sql
\l
```

Verify the `ConnectionStrings:PostgresConnection` User Secret and confirm that the configured PostgreSQL host, port, database, username, and password are correct.

---

### Swagger Page Not Loading

Verify package installation:

```powershell
dotnet list .\backend\backend.csproj package
```

Ensure the following package exists:

```text
Swashbuckle.AspNetCore
```

Verify the API versioning and Swagger configuration are registered:

```csharp
builder.Services.AddApiVersioningConfiguration();
builder.Services.AddSwaggerConfiguration();

app.UseSwaggerConfiguration();
```

Swagger is configured at the application root in Development. Open the exact
HTTP or HTTPS address printed by `dotnet run`; the v1 OpenAPI document is
available at `/swagger/v1/swagger.json`.

---

## Additional Documentation

Refer to the following documents for detailed implementation guidelines:

| Document | Purpose |
|----------|---------|
| local-development-commands.md | Copy-paste local backend commands |
| architecture.md | System architecture and design decisions |
| contribution.md | Contribution workflow and code review requirements |
| coding-standards.md | Coding standards and development conventions |
| api-guidelines.md | API design and REST conventions |
| database-guidelines.md | Database schema, migrations, and PostgreSQL standards |
| branching-strategy.md | Git workflow and branching model |

---
