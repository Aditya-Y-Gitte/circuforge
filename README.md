# Circuforge

Circuforge is an ASP.NET Core backend for sustainable manufacturing and
circular-economy workflows.

## Repository layout

- `backend/` - the ASP.NET Core Web API.
- `frontend/` - the static browser UI and backend integration guide.
- `backend/Modules/` - logical owners for domain entities, contracts,
  configurations, and services. Modules remain part of one API and one EF Core
  model; they are not separately deployed services.
- `backend/Data/ApplicationDbContext.cs` - the shared EF Core unit of work and
  model-mapping root.
- `tests/Circuforge.Backend.Tests/` - the repository's single test project.
- `Circuforge.sln` - solution containing the API and test projects.

Module ownership and cross-module transaction invariants are recorded in
[`backend/docs/cross-module-dependency-register.md`](backend/docs/cross-module-dependency-register.md).

## Prerequisites

- .NET 11 SDK

## Build and test

Run these commands from the repository root:

```shell
dotnet build Circuforge.sln
dotnet test Circuforge.sln
```

## Run the API

```shell
dotnet run --project backend/backend.csproj
```

The API requires local configuration for its database connection and JWT
signing key. See the [backend setup instructions](backend/README.md) before
running it.

## Documentation

- [Backend setup and configuration](backend/README.md)
- [Frontend API, authentication, and hosting setup](frontend/README.md)
- [Local backend command reference](backend/docs/local-development-commands.md)
- [Architecture](backend/docs/architecture.md)
- [Cross-module dependency register](backend/docs/cross-module-dependency-register.md)
- [Database guidelines](backend/docs/database-guidelines.md)
- [API guidelines](backend/docs/api-guidelines.md)
- [Coding standards](backend/docs/coding-standards.md)
- [Contribution guide](backend/docs/contribution.md)
