# Circuforge test project

This is the repository's single test project. Tests are grouped by their
execution style and domain:

- `Integration/` contains HTTP and host-level workflow tests that use
  `CircuforgeApplicationFactory`.
- `Unit/` contains direct service tests grouped by module.
- `Persistence/` contains EF Core model and relational-concurrency coverage.
- `TestData/` contains reusable deterministic test-data helpers.

Keep tests close to the module or behavior they verify. Reuse the existing
test factory, named test data, and collaborator fakes rather than embedding
unrelated setup in new tests. Do not add test projects beneath `backend/`:
the production project deliberately excludes that path from compilation.
