using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Migrations;

/// <inheritdoc />
public partial class _20261128153023_AddFacilityVerification : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "IsVerified",
            schema: "dev",
            table: "Plants",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<string>(
            name: "VerificationNotes",
            schema: "dev",
            table: "Plants",
            type: "text",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "VerifiedAt",
            schema: "dev",
            table: "Plants",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "VerifiedByUserId",
            schema: "dev",
            table: "Plants",
            type: "uuid",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "IsVerified",
            schema: "dev",
            table: "Plants");

        migrationBuilder.DropColumn(
            name: "VerificationNotes",
            schema: "dev",
            table: "Plants");

        migrationBuilder.DropColumn(
            name: "VerifiedAt",
            schema: "dev",
            table: "Plants");

        migrationBuilder.DropColumn(
            name: "VerifiedByUserId",
            schema: "dev",
            table: "Plants");
    }
}
