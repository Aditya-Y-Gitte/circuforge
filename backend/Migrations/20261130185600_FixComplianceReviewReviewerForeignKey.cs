using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Migrations;

/// <inheritdoc />
public partial class _20261130185600_FixComplianceReviewReviewerForeignKey : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            UPDATE "dev"."ComplianceReviews"
            SET "ReviewerUserId" = "ReviewerId";
            """);

        migrationBuilder.DropForeignKey(
            name: "FK_ComplianceReviews_Users_ReviewerId",
            schema: "dev",
            table: "ComplianceReviews");

        migrationBuilder.DropIndex(
            name: "IX_ComplianceReviews_ReviewerId",
            schema: "dev",
            table: "ComplianceReviews");

        migrationBuilder.DropColumn(
            name: "ReviewerId",
            schema: "dev",
            table: "ComplianceReviews");

        migrationBuilder.CreateIndex(
            name: "IX_ComplianceReviews_ReviewerUserId",
            schema: "dev",
            table: "ComplianceReviews",
            column: "ReviewerUserId");

        migrationBuilder.AddForeignKey(
            name: "FK_ComplianceReviews_Users_ReviewerUserId",
            schema: "dev",
            table: "ComplianceReviews",
            column: "ReviewerUserId",
            principalSchema: "dev",
            principalTable: "Users",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_ComplianceReviews_Users_ReviewerUserId",
            schema: "dev",
            table: "ComplianceReviews");

        migrationBuilder.DropIndex(
            name: "IX_ComplianceReviews_ReviewerUserId",
            schema: "dev",
            table: "ComplianceReviews");

        migrationBuilder.AddColumn<Guid>(
            name: "ReviewerId",
            schema: "dev",
            table: "ComplianceReviews",
            type: "uuid",
            nullable: false,
            defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

        migrationBuilder.Sql(
            """
            UPDATE "dev"."ComplianceReviews"
            SET "ReviewerId" = "ReviewerUserId";
            """);

        migrationBuilder.CreateIndex(
            name: "IX_ComplianceReviews_ReviewerId",
            schema: "dev",
            table: "ComplianceReviews",
            column: "ReviewerId");

        migrationBuilder.AddForeignKey(
            name: "FK_ComplianceReviews_Users_ReviewerId",
            schema: "dev",
            table: "ComplianceReviews",
            column: "ReviewerId",
            principalSchema: "dev",
            principalTable: "Users",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    }
}
