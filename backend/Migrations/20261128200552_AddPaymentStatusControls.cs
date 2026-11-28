using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Migrations;

/// <inheritdoc />
public partial class _20261128200552_AddPaymentStatusControls : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // PostgreSQL exposes xmin as a system column; only the EF model changes.
        migrationBuilder.CreateIndex(
            name: "IX_Payments_PaymentReference",
            schema: "dev",
            table: "Payments",
            column: "PaymentReference",
            unique: true,
            filter: "\"IsDeleted\" = false");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Payments_PaymentReference",
            schema: "dev",
            table: "Payments");
    }
}
