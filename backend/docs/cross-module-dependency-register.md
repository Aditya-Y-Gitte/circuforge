# Cross-Module Dependency Register

## Status and scope

This is a source-based register of the logical module boundaries currently
present in the modular-monolith. It records the dependencies that exist today;
it does not introduce an abstraction, change a route, alter a
database mapping, or authorize a change in business behaviour.

The register was compiled from `ApplicationDbContext`, entity/configuration
locations, and the service implementations under `backend/Modules` (with
shared infrastructure retained under `backend/Services`). A module label
describes **logical ownership**, not a
compile-time boundary: all modules still run in one ASP.NET Core application,
use the same `ApplicationDbContext`, and participate in the same EF Core
model.

Before moving a module, update the affected row(s), preserve the listed
invariants, and keep every currently atomic write in the same transaction.
Neither this register nor a folder move authorizes a database migration or
database update.

## Ownership map

| Logical owner | Data owned in the shared model | Current code evidence | Important consumers/dependencies |
| --- | --- | --- | --- |
| Identity | `User`, `Role`, `UserRole`, `RefreshToken`, `PasswordResetToken` | `Modules/Identity/Entities`, `Modules/Identity/Contracts`, `Modules/Identity/Configurations`, `Modules/Identity/Services` | Registration provisions users and role assignments; Audit records identity operations. |
| Master Data | `Sector`, `WasteCategory`, `WasteType`, `Unit`, `Location` | `Modules/MasterData/Entities`, `Modules/MasterData/Services`, `Modules/MasterData/Contracts`; HTTP endpoints remain under `Controllers/V1/Admin` | Industry uses sector/location, Waste uses waste type/unit, Exchange validates waste type and sector. |
| Registration | `RegistrationApplication`, status history, information requests, application documents | `Modules/Registration` | Approval provisions Industry, Plant, ContactPerson, Identity records, and Audit in one transaction; the activation workflow remains for legacy approved applications. |
| Industry | `Industry`, `ContactPerson`, `IndustryDocument`, `ESGProfile` | `Modules/Industry/Entities`, `Modules/Industry/Services`, `Modules/Industry/Contracts`; HTTP endpoints remain under `Controllers/V1/Industry` | Registration provisions its operational records; Waste, Marketplace, Exchange, Transactions, Compliance, and Government scope or validate work by industry. |
| Plant | `Plant` and `PlantStatuses` | `Modules/Plant/Entities`, `Modules/Plant/Configurations`, `Modules/Plant/Services`, `Modules/Plant/Contracts`; HTTP endpoints remain under Industry and Government controllers | Industry and Registration provision facilities; Waste and Marketplace depend on plant ownership and verification; Government verifies facilities. |
| Waste | `WasteInventory`, `MaterialPassport`, `WasteCertificate` | `Modules/Waste/Entities`, `Modules/Waste/Configurations`, `Modules/Waste/Services`, `Modules/Waste/Contracts`; HTTP endpoints remain under `Controllers/V1/Industry` | Marketplace projects inventory metadata; Exchange evaluates inventory/listing suitability; Transactions reserve and reconcile inventory. |
| Marketplace | `MarketplaceListing`, `FavoriteListing`, `MarketplaceInquiry`, `MarketplaceView` | `Modules/Marketplace/Entities`, `Modules/Marketplace/Configurations`, `Modules/Marketplace/Services`, `Modules/Marketplace/Contracts`; HTTP endpoints remain under `Controllers/V1/Industry` | Requires active Industry and verified Plant; exposes Waste and Master Data; Exchange starts from a listing; Transactions reserve and later reconcile listing quantity. |
| Exchange | `ExchangeMatch`, `ExchangeProposal`, `ExchangeAgreement` | `Modules/Exchange/Entities`, `Modules/Exchange/Services`, `Modules/Exchange/Contracts`; HTTP endpoints remain under `Controllers/V1/Industry` | Depends on Marketplace listings and active Industry records; Transactions are created from active agreements. |
| Transactions | `Transaction`, `Payment`, `Shipment`, `TransactionDocument` and their status enums | `Modules/Transactions/Entities`, `Modules/Transactions/Enums`, `Modules/Transactions/Configurations`, `Modules/Transactions/Services`, `Modules/Transactions/Contracts`; HTTP endpoints remain under `Controllers/V1/Industry` | Reads Exchange agreement/proposal/match/listing chain, validates Industry parties, and writes Marketplace/Waste reservation state in the same save operation. |
| Compliance | `ComplianceCertificate`, `ComplianceSubmission`, `ComplianceReview`, `CorrectiveAction` | `Modules/Compliance/Entities`, `Modules/Compliance/Contracts`, `Modules/Compliance/Services` | Government compliance workflows read/write Compliance records; government notices can create Notifications and Audit records. |
| Government | `ComplianceNotice`, `GeneratedReport` and Government endpoint orchestration | `Modules/Government/Entities`, `Modules/Government/Contracts`, `Modules/Government/Services`, `Controllers/V1/Government` | Reads Industry, Plant, Waste, Marketplace, Transactions, Compliance, Notifications, and Audit for oversight. It is an API/workflow owner, not the owner of those other records. |
| Notifications | `Notification`, `NotificationPreference` | `Modules/Notifications/Entities`, `Modules/Notifications/Contracts`, `Modules/Notifications/Services` | Registration and Government flows create or update notifications; caller transaction participation must be retained when writes are queued with a domain operation. |
| Audit | `AuditLog` | `Modules/Audit/Entities`, `Modules/Audit/Services` | Registration, Auth, Users/Roles, Government, and other workflows write audit entries directly through the shared context. |

`ApplicationDbContext` remains the shared EF Core unit of work and mapping
root. Entity configurations are discovered from the backend assembly, so any
future file relocation must preserve discovery and must not change namespaces,
table mappings, relationships, migration snapshot behaviour, or DbSet access.

## Confirmed cross-module workflows

| Owning workflow | Cross-module reads | Cross-module writes | Why the dependency exists | Required preservation when moving |
| --- | --- | --- | --- | --- |
| Registration application review and approval | Industry uniqueness checks; registration state; OrganizationAdmin role | Industry, Plant, ContactPerson, User, UserRole, AuditLog, registration status/history/remarks | Approval converts a pre-approval application into operational organization records and makes the applicant account login-ready. | `RegistrationApplicationReviewService` begins an explicit transaction before saving the combined changes. Keep the decision, provisioning, account creation, audit entry, and status changes atomic. |
| Legacy registration activation | Industry existence; Identity user and role assignments | User, UserRole, AuditLog | Supports approved applications submitted before password-at-registration was introduced. | `RegistrationApplicationActivationService` wraps its combined write in an explicit transaction. Preserve retry/error behaviour and role-assignment semantics. |
| Plant administration | Industry; Registration notification helper | Plant and registration-related notification work | Plants are industry-scoped and plant changes feed the registration workflow. | `PlantService` contains explicit transactions for its multi-record operations. Do not split its notification write from its owning operation without an equivalent atomic mechanism. |
| Waste inventory | Plant, WasteType, WasteCategory, Unit | WasteInventory, MaterialPassport, WasteCertificate | Inventory is owned by an industry plant and classified through master data. | Keep industry scoping, soft-delete filters, and quantity/status invariants. Marketplace and Transactions rely on `AvailableQuantity` and `ReservedQuantity`. |
| Marketplace listing | WasteInventory, WasteType/Category, Unit, Plant, Industry, WasteCertificate, Transaction | MarketplaceListing, favorites/inquiries/views | A seller may list only its active industry's inventory; publication requires a verified plant. Listing display projects inventory, master data, and certificates. | Preserve seller scoping, plant-verification checks, listing status transitions, and the active-transaction guard. `MarketplaceListingService` reads `Transactions` to prevent unsafe edits. |
| Exchange matching and proposals | MarketplaceListing, WasteInventory, Plant, Industry, Sector, WasteType | ExchangeMatch, ExchangeProposal, ExchangeAgreement | Compatibility and proposals derive from an eligible listing and active industry parties. | Preserve the listing/plant/industry eligibility predicates and the active-party validation. Do not turn the existing direct shared-model relationships into asynchronous behaviour during a relocation. |
| Transaction creation, cancellation, and completion | ExchangeAgreement, ExchangeProposal, ExchangeMatch, MarketplaceListing, WasteInventory, Industry, existing Transaction/Payment/Shipment data | Transaction, Payment, Shipment, TransactionDocument; MarketplaceListing and WasteInventory reservation/reconciliation fields | A transaction is made from an active agreement and reserves physical inventory. Completion or cancellation reconciles that reservation. | Keep the agreement-chain lookup, party authorization, quantity checks, concurrency handling, and all reservation adjustments in one EF save boundary. This is the highest-risk dependency in the current graph. |
| Government compliance action | ComplianceSubmission, Industry | ComplianceNotice, Notification, AuditLog and compliance review/status work | Government oversight issues notices and records traceable administrative actions. | `Government/ComplianceService` uses explicit transactions around notice, notification, and audit writes. Preserve authorization and transaction participation. |
| Government reporting and dashboards | Industry, Plant, WasteInventory, MarketplaceListing, Transaction, Compliance, Notification, AuditLog | GeneratedReport where reports are persisted | Government endpoints aggregate existing module-owned records for oversight and reporting. | Keep this as read-side orchestration; moving an underlying owner must not change government routes, projections, tenant filters, or serialization. |
| Notification and audit support | Caller-owned records as supplied by each workflow | Notification/NotificationPreference and AuditLog | These are cross-cutting records, currently persisted directly through the shared context. | Do not introduce an event bus or independently committed side effect during a folder move. Retain existing service lifetime and caller transaction behaviour. |

## Dependency graph and cycles

```text
Registration ──writes──> Industry + Identity + Audit
Master Data ──classifies──> Industry + Waste + Exchange
Industry ──owns──> Plant ──owns──> Waste
Waste ──supplies──> Marketplace ──feeds──> Exchange ──feeds──> Transactions
Transactions ──reserves/reconciles──> Marketplace + Waste
Marketplace ──guards edits with──> Transactions
Government ──orchestrates/observes──> Compliance, Industry, Waste, Marketplace,
                                      Transactions, Notifications, Audit
Registration + Government ──write──> Notifications/Audit
```

The cycles that must remain explicit during future moves are:

- **Marketplace <-> Transactions:** Marketplace checks for active transactions
  before allowing certain listing changes; Transactions adjust listing reserve
  and availability fields.
- **Marketplace -> Exchange -> Transactions -> Marketplace/Waste:** the
  agreement chain starts with a listing, while transaction execution changes
  the source listing and inventory quantities.
- **Registration -> Industry/Identity/Audit:** approval and legacy activation
  write records owned by different logical modules inside explicit transactions.
- **Government -> domain records plus Notifications/Audit:** Government
  endpoints are cross-domain orchestrators and should not be mistaken for the
  owner of every DbSet they use.

These are business and data dependencies, not evidence that a new interface,
event bus, separate DbContext, separate database, or distributed transaction
is appropriate. Such a design change requires a separately approved proposal.

## Relocation rules for the next batches

1. Move one logical owner at a time, retaining the existing entity namespace
   and `ApplicationDbContext` access until a separately reviewed boundary
   change is approved.
2. Inventory direct DbSet reads/writes for the owner before moving it; update
   this register with the actual paths after the move.
3. Keep database mappings, migrations, snapshot, routes, DI registrations,
   JSON contracts, authorization metadata, and tenant filters unchanged in a
   structural batch.
4. Treat a direct `SaveChanges` call as a behavioural boundary and preserve it.
   For the explicit `BeginTransaction` workflows listed above, preserve the
   same atomic set of writes.
5. For Marketplace, Exchange, and Transactions, regression checks must cover
   listing eligibility, reservation quantity, cancellation/completion
   reconciliation, concurrency conflicts, and party scoping before the next
   owner is moved.
6. Do not apply, create, delete, move, or regenerate EF migrations as part of
   an ownership relocation unless a separately approved schema change requires
   it.

## Evidence locations

- Shared model and configuration discovery:
  `Data/ApplicationDbContext.cs`
- Registration transactions and provisioning:
  `Modules/Registration/Services/RegistrationApplicationReviewService.cs` and
  `RegistrationApplicationActivationService.cs`
- Marketplace eligibility and transaction guard:
  `Modules/Marketplace/Services/MarketplaceListingService.cs`
- Exchange chain:
  `Modules/Exchange/Services/ExchangeMatchService.cs`,
  `ExchangeProposalService.cs`, and `ExchangeAgreementService.cs`
- Transaction reservation and reconciliation:
  `Modules/Transactions/Services/TransactionService.cs`
- Government compliance transaction:
  `Modules/Government/Services/ComplianceService.cs`

This register should be revised from the codebase after each structural batch;
it is intentionally a living record rather than a claim of enforced module
isolation.
