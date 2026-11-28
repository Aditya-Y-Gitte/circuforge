# Model gaps
1. Plant has no LocationId, so State filtering is not implemented.
2. No compatibility-rule model exists. CF-API-043 uses the highest-scoring persisted active ExchangeMatch as evidence and returns 404 when none exists.
3. File-storage services are empty. New certificate uploads are not included; listing details return existing certificates.
4. Add unique indexes for ListingCode, InventoryCode, and (UserId, MarketplaceListingId).
5. Configure WasteInventory.Version as a PostgreSQL concurrency token before relying on optimistic concurrency.
