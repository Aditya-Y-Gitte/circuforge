using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Migrations;

/// <inheritdoc />
public partial class _20261128130700_AddRegistrationApplicationDocuments : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "RegistrationApplicationDocuments",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                RegistrationApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                DocumentName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                DocumentType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                StorageKey = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: false),
                OriginalFileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                ContentType = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                FileSize = table.Column<long>(type: "bigint", nullable: false),
                Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                ApplicantVisibleRemarks = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                ReviewedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                ReviewedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                ReplacesDocumentId = table.Column<Guid>(type: "uuid", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RegistrationApplicationDocuments", x => x.Id);
                table.ForeignKey(
                    name: "FK_RegistrationApplicationDocuments_RegistrationApplicationDoc~",
                    column: x => x.ReplacesDocumentId,
                    principalSchema: "dev",
                    principalTable: "RegistrationApplicationDocuments",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_RegistrationApplicationDocuments_RegistrationApplications_R~",
                    column: x => x.RegistrationApplicationId,
                    principalSchema: "dev",
                    principalTable: "RegistrationApplications",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_RegistrationApplicationDocuments_Users_ReviewedByUserId",
                    column: x => x.ReviewedByUserId,
                    principalSchema: "dev",
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_RegistrationApplicationDocuments_RegistrationApplicationId_~",
            schema: "dev",
            table: "RegistrationApplicationDocuments",
            columns: new[] { "RegistrationApplicationId", "Status" });

        migrationBuilder.CreateIndex(
            name: "IX_RegistrationApplicationDocuments_ReplacesDocumentId",
            schema: "dev",
            table: "RegistrationApplicationDocuments",
            column: "ReplacesDocumentId");

        migrationBuilder.CreateIndex(
            name: "IX_RegistrationApplicationDocuments_ReviewedByUserId",
            schema: "dev",
            table: "RegistrationApplicationDocuments",
            column: "ReviewedByUserId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "RegistrationApplicationDocuments",
            schema: "dev");
    }
}
