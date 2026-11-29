# Repository guidance

## Architecture

- Circuforge is a .NET 11 modular monolith. `backend/Modules/` expresses
  logical ownership; it does not create separate applications, databases, or
  distributed transactions.
- `backend/Data/ApplicationDbContext.cs` remains the shared EF Core model and
  unit of work. Preserve existing DbSet access, mappings, routes, JSON
  contracts, and transaction boundaries during structural changes.
- Consult `backend/docs/cross-module-dependency-register.md` before moving a
  module or changing a cross-module workflow. Transactions, Marketplace,
  Waste, Registration, Notifications, and Audit have important atomic-write
  invariants.

## Database and migrations

- Do not apply migrations or update a database unless the user explicitly
  authorizes a named environment.
- Do not generate, rewrite, delete, or move migrations for a folder-only
  refactor. Commit a reviewed migration's source, designer file, and snapshot
  together when a model change requires one.
- The project targets EF Core 11. Use matching tooling. `migrations list
  --no-connect` verifies source discovery, not database connectivity or
  applied state.

## Tests and verification

- The single test project is `tests/Circuforge.Backend.Tests`.
- Place HTTP/host workflows in `Integration/`, direct service tests in `Unit/`,
  EF-model or relational checks in `Persistence/`, and reusable fixtures in
  `TestData/`.
- Prefer named reusable data and collaborator fakes/mocks. EF InMemory tests
  do not validate PostgreSQL transactions, constraints, migrations, or races;
  use the existing relational SQLite coverage or an isolated provider-realistic
  setup where those behaviors matter.
- For ordinary validation, run:

  ```powershell
  dotnet build Circuforge.sln --no-restore -warnaserror
  dotnet test Circuforge.sln --no-build --no-restore
  ```

## Documentation

- Keep `README.md`, `backend/README.md`, `backend/docs/architecture.md`, and
  `backend/docs/setup.md` aligned with the checked-in layout.
- Keep `backend/docs/local-development-commands.md` copy-pasteable and scoped
  to the current backend setup; do not put real secrets in documentation.
- Update the dependency register after an ownership relocation; do not let
  historical folder paths become the source of truth.
