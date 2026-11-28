# Backend gaps and completion status

## Completed

- Added optional plant locations and wired registry, waste-monitoring, and plant DTO workflows to location state.
- Kept compatibility evidence based on the highest-scoring persisted active `ExchangeMatch`; a separate rules model and formal compatibility weights are still not defined.
- Added scoped certificate upload/download, material-passport, transaction-document, and marketplace inquiry workflows, using the existing local file-storage implementation.
- Added unique indexes for listing codes, inventory codes, and `(UserId, MarketplaceListingId)`.
- Configured `WasteInventory.Version` to use PostgreSQL's `xmin` concurrency token and preserved the legacy `Version` column as `LegacyVersion`.
- Added exchange proposal creation, participant responses, and accepted-proposal agreement creation.
- Added transaction creation from active agreements, quantity reservation, release on cancellation, and stock reconciliation on completion. Existing transactions remain unreserved unless they were created through the new workflow.
- Prevented unverified facilities from publishing marketplace listings and completed related government-role access checks.

## Still unresolved

- `StateCircularity` is now calculated as completed transaction quantity divided by generated waste inventory quantity, by the source plant's state. Since state master data has no separate code field, `StateCode` is the uppercase state label until a canonical state-code source is added.
- User and role administration services are empty placeholders with no registered implementations or controller/API contract. Define the required operations and authorization policy before exposing these APIs.
- The migration has not been applied to a live PostgreSQL database. Back up the database and review existing duplicate values before applying its unique indexes.
