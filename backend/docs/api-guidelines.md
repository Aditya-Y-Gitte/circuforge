# API Guidelines

## Purpose

This document defines the API design, security, versioning, implementation, response, observability, batching, and testing standards for the Smart & Sustainable Manufacturing Platform backend.

The objective is to ensure all APIs are:

- Consistent
- Predictable
- Secure
- Scalable
- Maintainable
- Observable
- Well-documented

All APIs developed within this project must follow the standards defined in this document.

---

# Source of Truth

Swagger/OpenAPI is the official source of truth for API contracts.

The implementation, DTOs, endpoint behavior, and documentation must remain synchronized.

Whenever a discrepancy exists between implementation and documentation, it must be resolved immediately.

---

# API Design Principles

APIs should be:

- RESTful
- Resource-Oriented
- Stateless
- Consistent
- Secure
- Versionable
- Observable
- Easy to Consume

---

# API Versioning Strategy

The platform uses ASP.NET API Versioning with URL-segment versioning. Every
controller API declares a supported version, and every application API route
includes that version in its URL. The current supported version is `v1`.

---

## Current API Version

```text
v1
```

---

## Versioning Approach

The platform uses URL Segment Versioning.

Examples:

```text
/api/v1/admin/users

/api/v1/admin/roles

/api/v1/admin/sectors

/api/v1/government/registration-applications
```

Requests to application APIs without a version segment do not match a route.
The platform-level `/health` endpoint is intentionally outside API versioning
and allows unauthenticated infrastructure probes; the application health API
is `/api/v1/health`.

---

## Required Packages

```powershell
dotnet add .\backend\backend.csproj package Asp.Versioning.Mvc --version 10.2.1

dotnet add .\backend\backend.csproj package Asp.Versioning.Mvc.ApiExplorer --version 10.2.1
```

---

## Versioning Configuration

```csharp
builder.Services.AddApiVersioningConfiguration();
builder.Services.AddSwaggerConfiguration();
```

The configuration uses `UrlSegmentApiVersionReader`, does not assume a version
for an unversioned request, reports supported versions in response headers, and
generates API Explorer groups named `v1`, `v2`, and so on. Add the supported
version to each controller with `[ApiVersion("1.0")]` and include
`{version:apiVersion}` in its route template.

---

## Controller Example

```csharp
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
[ApiController]
public class IndustriesController : ControllerBase
{
}
```

---

## Swagger Versioning

Swagger/OpenAPI exposes a separate document for every supported API version.
In Development, the Swagger UI is served at the application root and links to
the generated version documents.

Examples:

```text
/swagger/v1/swagger.json
```

The Swagger UI links each generated document independently. A new document is
created when the application adds controllers that support another API version.

---

## When to Create a New Version

Create a new API version only when:

- Request contracts change
- Response contracts change
- Endpoint behavior changes
- Existing client integrations may break

---

## Changes Allowed Without a New Version

The following changes may be introduced without creating a new version:

- Optional request fields
- Optional response fields
- Additional endpoints
- Additional filters
- Additional sorting options
- Performance improvements
- Internal implementation changes

---

## Deprecation Policy

Before removing an API version:

1. Mark it as deprecated
2. Notify consumers
3. Provide migration guidance
4. Allow a migration window
5. Remove only after approval

---

# Resource Naming Standards

Use plural nouns representing business resources.

---

## Good

```text
/api/v1/users

/api/v1/industries

/api/v1/waste-listings

/api/v1/compliance-rules

/api/v1/government-reports
```

---

## Bad

```text
/api/v1/getUsers

/api/v1/createIndustry

/api/v1/saveReport

/api/v1/processData
```

---

# Controller Naming Standards

Controllers must follow a consistent naming convention.

Format:

```text
<Resource>Controller
```

Examples:

```text
UserController

IndustryController

WasteListingController

ComplianceRuleController

GovernmentReportController
```

Avoid:

```text
IndustryAPIController

IndustryManagementController

IndustryServicesController
```

Controllers should represent a single resource boundary.

---

# HTTP Method Standards

| Method | Purpose |
|----------|----------|
| GET | Retrieve Data |
| POST | Create Data |
| PUT | Replace Data |
| PATCH | Partial Update |
| DELETE | Remove Data |

---

## Examples

### Create Resource

```http
POST /api/v1/industries
```

### Retrieve Collection

```http
GET /api/v1/industries
```

### Retrieve Resource

```http
GET /api/v1/industries/1
```

### Update Resource

```http
PUT /api/v1/industries/1
```

### Delete Resource

```http
DELETE /api/v1/industries/1
```

---

# Route Design Standards

Use path parameters for resource identifiers.

---

## Good

```http
GET /api/v1/industries/1
```

---

## Bad

```http
GET /api/v1/industries?id=1
```

---

Use query parameters for:

- Filtering
- Sorting
- Pagination

---

## Examples

```http
GET /api/v1/industries?page=1&pageSize=20

GET /api/v1/industries?sector=manufacturing

GET /api/v1/industries?sortBy=name&sortOrder=asc
```

---

# Route Consistency Standards

Routes must always use plural resource names.

---

## Good

```text
/api/v1/users

/api/v1/industries

/api/v1/waste-listings

/api/v1/compliance-rules
```

---

## Bad

```text
/api/v1/user

/api/v1/industry

/api/v1/waste-listing
```

---

Use hyphen-separated names for multi-word resources.

---

## Good

```text
/api/v1/waste-listings

/api/v1/government-reports

/api/v1/compliance-rules
```

---

## Bad

```text
/api/v1/wasteListings

/api/v1/governmentReports

/api/v1/complianceRules
```

---

# Health Endpoint Standards

Every deployed environment must expose a health endpoint.

---

## Endpoint

```http
GET /health
```

---

## Purpose

Health endpoints are used by:

- Monitoring solutions
- Deployment pipelines
- Load balancers
- Container orchestration platforms

---

## Validation Checks

The endpoint should verify:

- API availability
- Database connectivity
- Critical dependencies

---

## Sample Response

```json
{
  "status": "Healthy",
  "database": "Available",
  "timestamp": "2026-11-17T09:45:00Z"
}
```

---

## Response Code

```http
200 OK
```

---

# Authentication & Authorization Guidelines

Authentication and authorization must be enforced consistently across the platform.

---

## Authentication Strategy

The platform uses:

```text
JWT Bearer Authentication
```

Responsibilities:

- User Authentication
- Token Validation
- Expiration Validation
- Identity Verification

---

## Access Token Claims

Access tokens are signed and include the issuer, audience, not-before and
expiration values, and a token identifier. Application claims include the
user subject, email, name, and the role selected for the session.
Industry-associated users also receive an `industryId` claim. The current
implementation does not emit an `iat` claim. JWT bearer authentication accepts
the role claim used for authorization; login only accepts the three built-in
authentication roles listed below.

```text
iss, aud, nbf, exp, jti
sub, email, name, role
industryId (when the user belongs to an industry)
```

---

## Token Example

Simplified example; `industryId` is omitted for platform and government users:

```json
{
  "iss": "Circuforge.Backend",
  "aud": "Circuforge.Client",
  "sub": "user-guid",
  "email": "user@domain.com",
  "name": "Example User",
  "role": "INDUSTRY_ADMIN",
  "industryId": "industry-guid",
  "nbf": 1784535600,
  "exp": 1784536500,
  "jti": "8d1cfb9b-b3df-4822-ae2f-f69ad2df7d8e"
}
```

---

## Configured Token Lifetimes

The checked-in defaults are an access-token lifetime of 15 minutes, a standard
refresh-token lifetime of 7 days, a remember-me refresh-token lifetime of 30
days, and a 60-second JWT clock skew. These values are configurable through the
`Jwt` settings and validated at startup.

---

## Authorization Strategy

Authorization uses three built-in authentication roles:

| Role | Access |
| --- | --- |
| `SUPER_ADMIN` | Platform-wide administration, including role and master-data management, plus government workflows. |
| `GOVERNMENT_USER` | Government review, monitoring, and oversight workflows. |
| `INDUSTRY_ADMIN` | Organization-scoped administration and operational workflows. |

The role-management API supports custom role records, but custom roles cannot
be assigned through user administration or used to authenticate. The fallback
authorization policy requires authentication; endpoints are public only when
explicitly marked `[AllowAnonymous]`.

---

## Public Endpoint Examples

```text
POST /api/v1/auth/login
POST /api/v1/auth/refresh
POST /api/v1/auth/logout
POST /api/v1/auth/forgot-password
POST /api/v1/auth/reset-password
```

---

## Protected Endpoint Examples

```text
GET /api/v1/admin/sectors                         SUPER_ADMIN
GET /api/v1/admin/users                           SUPER_ADMIN or INDUSTRY_ADMIN
GET /api/v1/government/registration-applications  GOVERNMENT_USER or SUPER_ADMIN
GET /api/v1/industry/plants                          INDUSTRY_ADMIN
```

---

## Authorization Example

```csharp
[Authorize]
public class IndustryController : ControllerBase
{
}
```

---

## Role-Based Example

```csharp
[Authorize(Policy = AuthorizationPolicies.GovernmentSuperAdmin)]
public async Task<IActionResult> Create()
{
}
```

---

## Security Rules

Never expose:

- Passwords
- Password Hashes
- JWT Tokens
- Secrets
- Internal Security Identifiers
- Database Credentials

Authentication and authorization decisions must always be performed server-side.

---

# DTO Standards

All external API contracts must use DTOs.

Entity models must never be exposed directly.

---

## Request DTO Example

```csharp
public class CreateIndustryRequest
{
    public string Name { get; set; } = string.Empty;

    public string Sector { get; set; } = string.Empty;
}
```

---

## Response DTO Example

```csharp
public class IndustryResponse
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Sector { get; set; } = string.Empty;
}
```

---

# Response Contract Strategy

The platform uses different response formats for successful and failed operations.

---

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

provided by ASP.NET Core.

---

## Success Response Example

```json
{
  "success": true,
  "message": "Industry created successfully",
  "data": {
    "id": 1
  }
}
```

---

## Validation Error Example

```json
{
  "type": "validation-error",
  "title": "Validation Failed",
  "status": 400,
  "detail": "Industry name is required"
}
```

---

## ApiResponse<T>

```csharp
public class ApiResponse<T>
{
    public bool Success { get; set; }

    public string? Message { get; set; }

    public T? Data { get; set; }
}
```

---

## PagedResponse<T>

```csharp
public class PagedResponse<T>
{
    public bool Success { get; set; }

    public IEnumerable<T> Data { get; set; } = [];

    public int Page { get; set; }

    public int PageSize { get; set; }

    public int TotalRecords { get; set; }

    public int TotalPages { get; set; }
}
```

---

# Pagination Standards

Endpoints returning collections must support pagination.

---

## Request Example

```http
GET /api/v1/industries?page=1&pageSize=20
```

---

## Default Values

| Parameter | Value |
|------------|---------|
| page | 1 |
| pageSize | 20 |

---

## Maximum Page Size

```text
100
```

---

## Pagination Validation Rules

```text
page >= 1

pageSize >= 1

pageSize <= 100
```

Invalid pagination requests must return:

```http
400 Bad Request
```

---

## Paged Response Example

```json
{
  "success": true,
  "data": [],
  "page": 1,
  "pageSize": 20,
  "totalRecords": 150,
  "totalPages": 8
}
```

---

# Filtering Standards

Filtering should be implemented using query parameters.

Examples:

```http
GET /api/v1/industries?sector=automotive

GET /api/v1/industries?isActive=true

GET /api/v1/waste-listings?material=plastic
```

---

# Query Parameter Naming Standards

Query parameters must use camelCase.

---

## Good

```text
page

pageSize

sortBy

sortOrder

industryId

wasteType
```

---

## Bad

```text
PageSize

page_size

SORT_BY

industry_id
```

---

# Sorting Standards

Sorting should use query parameters.

Examples:

```http
GET /api/v1/industries?sortBy=name

GET /api/v1/industries?sortBy=createdAt

GET /api/v1/industries?sortBy=name&sortOrder=desc
```

---

## Supported Sort Orders

```text
asc

desc
```

---

# Idempotency Standards

Endpoints that may be retried must support idempotent behavior.

---

## Applicable Scenarios

- Batch Imports
- Compliance Submissions
- Marketplace Submissions
- Government Reporting
- Integration Synchronization

---

## Header

```http
Idempotency-Key
```

---

## Example

```http
Idempotency-Key: 3e4c0d88-74c6-4dcb-bc79-74fdb0dd6dce
```

---

## Behavior

Repeated requests with the same idempotency key must never create duplicate records.

---

# Response Batching & Bulk Operations

Batch APIs should be implemented for high-volume operations.

---

## Example Use Cases

- Industry Imports
- Waste Listing Imports
- Compliance Record Uploads
- Government Data Synchronization

---

## Endpoint Convention

```text
POST /api/v1/industries/batch

POST /api/v1/waste-listings/batch

POST /api/v1/compliance-rules/batch
```

---

## Batch Request Example

```json
{
  "items": [
    {
      "name": "Industry A"
    },
    {
      "name": "Industry B"
    }
  ]
}
```

---

## Partial Success Policy

Default behavior:

```text
One failed item must not fail the entire batch.
```

Valid items should continue to be processed.

---

## Batch Response Example

```json
{
  "success": true,
  "processed": 98,
  "failed": 2,
  "errors": [
    {
      "index": 5,
      "message": "Industry already exists"
    }
  ]
}
```

---

## Full Rollback Scenarios

Transactional rollback should only be used when explicitly required by business rules.

Examples:

- Financial Operations
- Regulatory Submissions
- Multi-Step State Transitions

---

# Status Code Standards

| Status Code | Meaning |
|------------|----------|
| 200 | Success |
| 201 | Resource Created |
| 204 | No Content |
| 400 | Validation Error |
| 401 | Unauthorized |
| 403 | Forbidden |
| 404 | Resource Not Found |
| 409 | Conflict |
| 500 | Internal Server Error |

---

# Resource Creation Standards

Any endpoint returning:

```http
201 Created
```

must include a Location header.

---

## Example

```http
201 Created

Location: /api/v1/industries/123
```

---

## ASP.NET Example

```csharp
return CreatedAtAction(
    nameof(GetById),
    new { id = industry.Id },
    industry);
```

---

# Validation Standards

Input validation must occur before business logic execution.

Validation failures should return:

```http
400 Bad Request
```

---

# Error Response Standards

The platform uses RFC7807-aligned error responses.

---

## Validation Error Example

```json
{
  "type": "validation-error",
  "title": "Validation Failed",
  "status": 400,
  "detail": "Industry name is required"
}
```

---

## Resource Not Found Example

```json
{
  "type": "resource-not-found",
  "title": "Resource Not Found",
  "status": 404,
  "detail": "Industry does not exist"
}
```

---

## Internal Error Example

```json
{
  "type": "server-error",
  "title": "Unexpected Error",
  "status": 500,
  "detail": "An unexpected error occurred",
  "correlationId": "<generated-correlation-id>"
}
```

---

## ASP.NET Recommendation

Use:

```csharp
ProblemDetails

ValidationProblemDetails
```

wherever practical.

---

# Request Correlation & Traceability

Every request must be traceable.

---

## Correlation Header

```http
X-Correlation-Id
```

---

## Example

```http
X-Correlation-Id: 8d1cfb9b-b3df-4822-ae2f-f69ad2df7d8e
```

---

## Behavior

If a correlation identifier is missing:

- Generate one
- Attach it to request context
- Include it in logs
- Include it in error responses

---

## Purpose

Correlation IDs support:

- Debugging
- Monitoring
- Auditing
- Production Incident Investigation

---

# Logging & Observability Standards

Logging is mandatory.

---

## Log These Events

- Application Startup
- Application Shutdown
- Authentication Failures
- Authorization Failures
- Database Failures
- Migration Execution
- External API Failures
- Unhandled Exceptions

---

## Log Levels

| Level | Usage |
|---------|---------|
| Trace | Detailed Debugging |
| Debug | Diagnostics |
| Information | Business Events |
| Warning | Recoverable Issues |
| Error | Failed Operations |
| Critical | System-Level Failures |

---

## Never Log

Do not log:

- Passwords
- Password Hashes
- JWT Tokens
- API Keys
- Secrets
- Connection Strings
- Personally Identifiable Information (PII)

---

## Required Log Context

Where possible include:

- Timestamp
- Correlation ID
- User Identifier
- Request Path

---

# Async Standards

All database-backed APIs must use asynchronous operations.

---

## Good

```csharp
public async Task<IActionResult> GetAll()
{
    var industries = await _service.GetAllAsync();

    return Ok(industries);
}
```

---

## Bad

```csharp
public IActionResult GetAll()
{
    var industries = _service.GetAllAsync().Result;

    return Ok(industries);
}
```

---

# Swagger Documentation Standards

Every public API must be documented.

Swagger documentation should include:

- Summary
- Description
- Request DTO
- Response DTO
- Status Codes
- Authentication Requirements

---

# API Lifecycle

Every API should progress through the following lifecycle:

```text
Requirements
      ↓
Design
      ↓
Development
      ↓
Swagger Documentation
      ↓
Testing
      ↓
Code Review
      ↓
Merge
      ↓
Release
      ↓
Monitoring
      ↓
Maintenance
```

---

# Endpoint Testing Checklist

Every endpoint must be tested before raising a Pull Request.

---

## Functional Testing

Verify:

- Correct business behavior
- Correct database behavior
- Expected workflow execution

---

## Response Validation

Verify:

- Correct status code
- Correct response format
- Expected data returned
- Error handling behavior

---

## Authentication Testing

Verify:

- Unauthenticated requests fail
- Invalid tokens fail
- Expired tokens fail
- Role restrictions work

---

## Pagination Testing

Verify:

- First Page
- Last Page
- Empty Page
- Maximum Page Handling

---

## Filtering & Sorting Testing

Verify:

- Single Filter
- Multiple Filters
- Sorting Behavior
- Invalid Filter Handling

---

## Error Scenario Testing

Verify:

```http
400 Bad Request
401 Unauthorized
403 Forbidden
404 Not Found
409 Conflict
500 Internal Server Error
```

---

## Swagger Verification

Verify:

- Endpoint appears in Swagger
- Request DTO documented
- Response DTO documented
- Status Codes documented

---

## Database Verification

Verify:

- Create operations
- Update operations
- Delete operations
- Retrieval operations

---

# API Review Checklist

Before raising a Pull Request verify:

- Route follows standards
- API versioning follows standards
- DTOs are used
- Authentication implemented where required
- Authorization implemented where required
- Validation implemented
- Correct status codes returned
- Pagination implemented where required
- Filtering implemented where required
- Swagger updated
- Logging implemented where necessary
- Sensitive data protected

---

# Definition of Done

An API is considered complete when:

- Endpoint implemented
- DTOs implemented
- Service layer implemented
- Repository layer implemented
- Authentication implemented where required
- Authorization implemented where required
- Validation implemented
- Error handling implemented
- Pagination implemented where required
- Swagger documentation completed
- Endpoint tested
- Documentation updated

---

## Related Documentation

- `README.md`
- `docs/setup.md`
- `docs/architecture.md`
- `docs/contribution.md`
- `docs/coding-standards.md`
- `docs/database-guidelines.md`
- `docs/branching-strategy.md`