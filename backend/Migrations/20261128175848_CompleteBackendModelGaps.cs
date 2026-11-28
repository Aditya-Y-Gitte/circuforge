using System;
using backend.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Migrations;

/// <inheritdoc />
[DbContext(typeof(ApplicationDbContext))]
[Migration("20261128175848_CompleteBackendModelGaps")]
public partial class _20261128175848_CompleteBackendModelGaps : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_FavoriteListings_UserId",
            schema: "dev",
            table: "FavoriteListings");

        migrationBuilder.RenameColumn(
            name: "Version",
            schema: "dev",
            table: "WasteInventories",
            newName: "LegacyVersion");

        migrationBuilder.AddColumn<Guid>(
            name: "LocationId",
            schema: "dev",
            table: "Plants",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "InventoryReserved",
            schema: "dev",
            table: "Transactions",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.CreateIndex(
            name: "IX_WasteInventories_InventoryCode",
            schema: "dev",
            table: "WasteInventories",
            column: "InventoryCode",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Plants_LocationId",
            schema: "dev",
            table: "Plants",
            column: "LocationId");

        migrationBuilder.CreateIndex(
            name: "IX_MarketplaceListings_ListingCode",
            schema: "dev",
            table: "MarketplaceListings",
            column: "ListingCode",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_FavoriteListings_UserId_MarketplaceListingId",
            schema: "dev",
            table: "FavoriteListings",
            columns: new[] { "UserId", "MarketplaceListingId" },
            unique: true);

        migrationBuilder.AddForeignKey(
            name: "FK_Plants_Locations_LocationId",
            schema: "dev",
            table: "Plants",
            column: "LocationId",
            principalSchema: "dev",
            principalTable: "Locations",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Plants_Locations_LocationId",
            schema: "dev",
            table: "Plants");

        migrationBuilder.DropIndex(
            name: "IX_WasteInventories_InventoryCode",
            schema: "dev",
            table: "WasteInventories");

        migrationBuilder.DropIndex(
            name: "IX_Plants_LocationId",
            schema: "dev",
            table: "Plants");

        migrationBuilder.DropIndex(
            name: "IX_MarketplaceListings_ListingCode",
            schema: "dev",
            table: "MarketplaceListings");

        migrationBuilder.DropIndex(
            name: "IX_FavoriteListings_UserId_MarketplaceListingId",
            schema: "dev",
            table: "FavoriteListings");

        migrationBuilder.DropColumn(
            name: "LocationId",
            schema: "dev",
            table: "Plants");

        migrationBuilder.DropColumn(
            name: "InventoryReserved",
            schema: "dev",
            table: "Transactions");

        migrationBuilder.RenameColumn(
            name: "LegacyVersion",
            schema: "dev",
            table: "WasteInventories",
            newName: "Version");

        migrationBuilder.CreateIndex(
            name: "IX_FavoriteListings_UserId",
            schema: "dev",
            table: "FavoriteListings",
            column: "UserId");
    }
}
