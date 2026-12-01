# Smart & Sustainable Manufacturing Platform - Backend

Backend REST API for the Smart & Sustainable Manufacturing Platform.

The platform enables digital workflows supporting:

- Sustainable Manufacturing
- Circular Economy Initiatives
- Industrial Waste Exchange
- Compliance Management
- ESG & Sustainability Reporting
- Government Analytics
- Industry Collaboration
- Resource Optimization

---

# Project Status

## Current architecture

Circuforge is a modular monolith. `Modules/` contains the logical owners for
Identity, Registration, Master Data, Industry, Plant, Waste, Marketplace,
Exchange, Transactions, Compliance, Government, Notifications, and Audit.
All modules run in this one API and share `ApplicationDbContext`; the folder
layout does not introduce separate databases, HTTP calls, or distributed
transactions.

Controllers retain HTTP endpoint ownership. Cross-module workflows must keep
their current EF Core save/transaction boundary, especially the Marketplace,
Exchange, and Transactions reservation chain. See
[`docs/cross-module-dependency-register.md`](docs/cross-module-dependency-register.md)
for current ownership and dependencies.

---

# Technology Stack

| Component | Technology |
|------------|------------|
| Runtime | .NET 11 |
| Framework | ASP.NET Core Web API |
| Database | PostgreSQL |
| ORM | Entity Framework Core |
| Database Provider | Npgsql |
| API Documentation | Swagger / OpenAPI |

---

# Quick Start

## Prerequisites

- .NET 11 SDK
- PostgreSQL 15+
- Git

---

## Clone Repository

```bash
git clone https://10.23.240.61/Oct_29_Pune/Oct_29_Smart_and_Sustainable_Manufacturing.git
cd backend
```

---

## Restore Packages

```bash
dotnet restore
```

---

## Build

```bash
dotnet build
```

---

## Run

```bash
dotnet run
```

## Interactive service console

From the repository root, start the terminal console with:

```powershell
dotnet run --project .\backend\backend.csproj -- console
```

The console uses the configured application database and existing application
services. It supports login/logout, applicant registration tracking,
registration-document uploads/downloads and replacements, information-request
resubmission, and approved-account sign-in. Applicants choose a password during
registration and can sign in with their primary-contact email and
`INDUSTRY_ADMIN` role as soon as the application is approved. Applicants can
track the review using their one-time reference and secret; pending applicants
see the current status, while rejected applicants see the applicant-visible
decision reason in their status history. Industry users can manage their
profile, plants, documents, waste inventory, material passports, certificates,
marketplace listings, favorites, inquiries, exchange recommendations and
proposals, transactions, payments, shipments, transaction documents,
compliance submissions and certificates, corrective actions, analytics,
reports, notifications, and notification preferences. Platform administration
covers users, roles, sectors, units, waste categories, and the legacy industry
approval queue. Government users can review registration applications and
documents, verify facilities, inspect industry/waste/compliance dashboards,
manage notifications, and generate CSV reports. User creation displays a
one-time password-reset code; verify the recipient independently and deliver
the code only through a trusted channel. Direct legacy industry approval is
retired and must be completed through Government registration-application
review. Generated reports and downloaded documents are saved beneath
`console-output/` in the current working directory.

---

# Configuration

Local development secrets must be stored using .NET User Secrets. Do not store PostgreSQL passwords, database connection strings, or JWT signing keys in `appsettings.json` or `appsettings.Development.json`.

The project’s committed `UserSecretsId` identifies the local secrets store. The secret values remain outside the repository and must be configured separately by each developer.

## Migrations

Committed EF Core migration source, designer files, and the model snapshot are
source-controlled together under `Migrations/`. Review the generated files as
one change. Do not hand-edit an applied migration, regenerate the snapshot as
part of a folder-only refactor, or apply migrations automatically at API
startup. Generate and review a migration only when a reviewed model change
requires one; apply it only to an explicitly approved environment.

From the repository root, initialize User Secrets if they have not already been initialized:

```powershell
dotnet user-secrets init `
    --project .\backend\backend.csproj
```

Configure the local PostgreSQL connection string:

```powershell
dotnet user-secrets set `
    "ConnectionStrings:PostgresConnection" `
    "Host=localhost;Port=5432;Database=circuforge;Username=postgres;Password=YOUR_LOCAL_POSTGRES_PASSWORD;Include Error Detail=true" `
    --project .\backend\backend.csproj
```

Replace the database name, username, and password with the values for your local PostgreSQL installation.

Generate and configure a local JWT signing key:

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

Verify that the required secrets are configured:

```powershell
dotnet user-secrets list `
    --project .\backend\backend.csproj
```

The output should contain these configuration keys:

```text
ConnectionStrings:PostgresConnection
Jwt:SigningKey
```

Do not commit, share, or include the output of `dotnet user-secrets list` in logs, screenshots, documentation, or pull requests.

## Deployment readiness

The filesystem storage implementation supports a durable shared volume without
requiring a cloud-storage provider. In production, set
`FileStorage__RootPath` to an absolute path on a persistent volume mounted at
the same path by every API instance. The API rejects a relative production
storage path at startup; `/health` checks PostgreSQL connectivity and confirms
the configured volume is writable. `/api/v1/health` is a liveness endpoint and
does not validate dependencies.

The local frontend origin `http://localhost:3000` is allowed by the
Development CORS policy. Production requires at least one exact HTTPS frontend
origin in `Cors__AllowedOrigins__0` (additional origins use `__1`, `__2`, and
so on); other environments use only the configured origins. Production enables
HSTS and HTTPS redirection. When
TLS terminates at a reverse proxy, configure that proxy and the hosting
environment to preserve the original HTTPS scheme and trust forwarded headers
only from known proxy addresses. Configure each trusted proxy IP with
`ForwardedHeaders__KnownProxies__0` (and subsequent indexed entries when
needed); forwarded headers from unknown proxies are not trusted.

Before deploying a release:

1. Take and verify a PostgreSQL backup, and confirm the shared file volume is
   included in the backup and restore plan.
2. Generate an EF migration script for the release, review the SQL and its
   rollback implications, and apply it to a staging copy before production.
   Do not rely on application startup to apply migrations automatically.
3. During the deployment window, take a fresh backup, apply the reviewed
   migration, deploy the matching API version, and verify `/health` and the
   affected workflows.
4. If deployment fails, redeploy the previous API version. Restore the
   database and file-volume backups together when the new schema or stored
   data is incompatible with that version; do not assume an EF migration can
   be safely reversed.
5. Store database and JWT secrets in the deployment secret manager. Rotate
   exposed credentials before deployment, roll the replacement secrets to
   all instances, restart them, and verify database connectivity and
   authentication. Never include secret values in release logs.

## Password recovery without email delivery

The backend does not send password-reset emails or return reset codes from the
anonymous forgot-password endpoint. The reset screen should tell the user to
contact their organization administrator or platform support. This response
is the same for every submitted email address.

An organization administrator can issue a single-use code for an active user
in the same organization:

```text
POST /api/v1/auth/admin/password-reset/{userId}
```

Platform administrators can issue a code for any active user. The endpoint
returns the raw code once; only its hash is stored. The administrator must
verify the user's identity through an independently trusted channel and give
them the code outside the reset UI. The code expires after 30 minutes. The
user submits the code, their email, and a new password to:

```text
POST /api/v1/auth/reset-password
```

Platform and organization administrators can also create accounts through
`POST /api/v1/admin/users`. The request does not accept an initial password:
the backend generates an unknown random password, then returns a one-time reset
code in the creation response. The administrator must hand off that code using
the same independently verified process described above. Organization
administrators can only create and manage users in their own organization, and
can only assign `INDUSTRY_ADMIN`. Platform administrators manage all users and
can assign supported non-platform roles.

The built-in authentication roles are:

| Role | Access |
| --- | --- |
| `SUPER_ADMIN` | Platform-wide administration, including role and master-data management, plus government workflows. |
| `GOVERNMENT_USER` | Government review, monitoring, and oversight workflows. |
| `INDUSTRY_ADMIN` | Organization-scoped administration and operational workflows. |

Only these built-in roles can be used to log in or assigned through user
administration. The role-management API lets a `SUPER_ADMIN` create, update,
and deactivate custom role records, but custom roles cannot authenticate or
grant access through the current authorization policies.

The user administration API supports paginated listing, profile updates,
activation/deactivation, and role assignment/removal. Deactivation revokes the
user's active refresh and password-reset tokens. Users must retain at least one
active role. The UI must treat a creation response's reset code as one-time
secret data: show it only once and never persist it in browser storage, logs,
analytics, or audit records.

The admin UI must show the code only once, warn against sharing it through an
unverified channel, and never persist it in browser storage, logs, analytics,
or audit records. If the code is lost or expires, an administrator must issue
a new one. An administrator cannot issue a code for their own account; they
must contact a platform administrator. Password reset revokes the user's
active sessions.

## Database initialization and demo data

EF Core migrations create the schema but do not seed application data. After
applying all current migrations to a clean development database, use one of the
explicit seed workflows:

- `dotnet run --project .\backend\backend.csproj -- seed-identity` creates the
  three built-in roles and two initial platform/government accounts. It
  generates passwords only for newly created accounts and prints those
  credentials once; reruns leave existing passwords unchanged.
- [`scripts/seed-mock-data.ps1`](scripts/seed-mock-data.ps1) creates the
  connected Sugar, Paper, Steel, and Cement demo dataset, including six demo
  accounts. It confirms the target database and generates and prints new demo
  passwords on every run, resetting those demo accounts' passwords.

The mock-data workflow is for authorized development/test databases only. Use
the migration and mock-data instructions in
[`docs/setup.md`](docs/setup.md#seed-industry-mock-data). Run `seed-identity`
as well only if you also want the two non-demo bootstrap accounts; the mock
dataset already includes its own platform and government demo accounts.

## Transaction payment verification

The buyer submits a payment as `Pending`. Only a seller organization
administrator can verify or reject it:

```text
PATCH /api/v1/transactions/{transactionId}/payments/{paymentId}/status
```

Allowed transitions are `Pending` to `Processing`, `Paid`, `Failed`, or
`Cancelled`; `Processing` to `Paid`, `Failed`, or `Cancelled`; and `Paid` to
`Refunded`. A separately recorded `Refund` payment can move from `Pending` or
`Processing` to `Refunded`, up to the net amount already paid. Verified paid
totals cannot exceed the transaction total. Payment references are unique
among active payments.

## Inventory and API errors

Inventory creation accepts the plant, waste type, unit, total quantity,
availability date, classification, and optional descriptive fields. The API
derives initial available and reserved quantities, inventory code, and status;
clients must not submit those server-managed values. API failures use
`application/problem+json` responses with a trace identifier. Stale writes and
database uniqueness, relationship, serialization, or deadlock conflicts return
HTTP 409; clients should refresh the affected resource before retrying.

Before deploying the payment migration, check for duplicate active payment
references and resolve any results before applying its unique index:

```sql
SELECT "PaymentReference", COUNT(*)
FROM dev."Payments"
WHERE "IsDeleted" = FALSE
GROUP BY "PaymentReference"
HAVING COUNT(*) > 1;
```

The application reads the PostgreSQL connection string through ASP.NET Core configuration:

```csharp
builder.Configuration.GetConnectionString(
    "PostgresConnection");
```

When the application runs in the `Development` environment, ASP.NET Core automatically loads the locally configured User Secrets. No secret values need to be added to `appsettings.json`.

For complete setup instructions, refer to:

```text
docs/setup.md
```

# Environment Schema Status

The current EF Core model and committed migrations target the `dev` PostgreSQL
schema. Environment-specific schema selection for staging and production is
not implemented, despite the intended mapping documented in earlier versions
of this file. Do not apply these migrations to staging or production until
schema selection and migration-history handling are implemented and verified
against a staging database. The generated migration script also leaves the EF
migration-history table unqualified, so its placement depends on the
PostgreSQL connection's `search_path`; verify that separately before any
migration run.

For details, refer to:

```text
docs/database-guidelines.md
```

---

# API Endpoints

| Endpoint | Description |
|-----------|-------------|
| `/` | Service Status |
| `/swagger` | API Documentation |
| `/health` | Health Check |
| `/api/v1/*` | Application APIs |

---

## Local Development

Application:

```text
http://localhost:5000
```

Swagger:

```text
http://localhost:5000/swagger
```

---

# Core Business Domains

- Industry Management
- Waste Exchange Marketplace
- Circular Economy Workflows
- Sustainability Tracking
- Compliance Management
- Government Reporting & Analytics
- User & Access Management
- Notifications
- Audit & Monitoring

---

# Documentation

| Document | Purpose |
|-----------|---------|
| `docs/setup.md` | Local setup and environment configuration |
| `docs/local-development-commands.md` | Copy-paste local backend commands |
| `docs/architecture.md` | System architecture and design decisions |
| `docs/database-guidelines.md` | Database standards, migrations, and schema management |
| `docs/api-guidelines.md` | API design and REST conventions |
| `docs/coding-standards.md` | Coding conventions and development standards |
| `docs/contribution.md` | Contribution workflow and pull request requirements |
| `docs/branching-strategy.md` | Git branching and release strategy |

---

# Development Workflow

1. Follow setup instructions from `docs/setup.md`
2. Follow coding standards from `docs/coding-standards.md`
3. Follow API standards from `docs/api-guidelines.md`
4. Follow database standards from `docs/database-guidelines.md`
5. Follow contribution process from `docs/contribution.md`
6. Follow branching strategy from `docs/branching-strategy.md`

---

# License

This project is developed as part of the Smart & Sustainable Manufacturing Initiative (ILP Training Program).
