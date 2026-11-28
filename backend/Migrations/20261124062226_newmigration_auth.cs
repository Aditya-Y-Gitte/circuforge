using System;
using backend.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Migrations;

/// <inheritdoc />
[DbContext(typeof(ApplicationDbContext))]
[Migration("20261124062226_newmigration_auth")]
public partial class _20261124062226_newmigration_auth : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_RefreshTokens_Users_UserId",
            schema: "dev",
            table: "RefreshTokens");

        migrationBuilder.DropForeignKey(
            name: "FK_UserRoles_Roles_RoleId",
            schema: "dev",
            table: "UserRoles");

        migrationBuilder.DropForeignKey(
            name: "FK_UserRoles_Users_UserId",
            schema: "dev",
            table: "UserRoles");

        migrationBuilder.DropIndex(
            name: "IX_UserRoles_UserId",
            schema: "dev",
            table: "UserRoles");

        migrationBuilder.DropIndex(
            name: "IX_RefreshTokens_UserId",
            schema: "dev",
            table: "RefreshTokens");

        migrationBuilder.DropColumn(
            name: "Token",
            schema: "dev",
            table: "RefreshTokens");

        migrationBuilder.AddColumn<long>(
            name: "Version",
            schema: "dev",
            table: "WasteInventories",
            type: "bigint",
            nullable: false,
            defaultValue: 0L);

        migrationBuilder.AlterColumn<string>(
            name: "Phone",
            schema: "dev",
            table: "Users",
            type: "character varying(30)",
            maxLength: 30,
            nullable: true,
            oldClrType: typeof(string),
            oldType: "text",
            oldNullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "PasswordHash",
            schema: "dev",
            table: "Users",
            type: "character varying(1000)",
            maxLength: 1000,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "text");

        migrationBuilder.AlterColumn<string>(
            name: "LastName",
            schema: "dev",
            table: "Users",
            type: "character varying(100)",
            maxLength: 100,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "text");

        migrationBuilder.AlterColumn<string>(
            name: "FirstName",
            schema: "dev",
            table: "Users",
            type: "character varying(100)",
            maxLength: 100,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "text");

        migrationBuilder.AlterColumn<string>(
            name: "Email",
            schema: "dev",
            table: "Users",
            type: "character varying(320)",
            maxLength: 320,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "text");

        migrationBuilder.AddColumn<int>(
            name: "FailedLoginAttempts",
            schema: "dev",
            table: "Users",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<DateTime>(
            name: "LastFailedLoginAt",
            schema: "dev",
            table: "Users",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "LockoutEnd",
            schema: "dev",
            table: "Users",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "Name",
            schema: "dev",
            table: "Roles",
            type: "character varying(50)",
            maxLength: 50,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "text");

        migrationBuilder.AlterColumn<string>(
            name: "DisplayName",
            schema: "dev",
            table: "Roles",
            type: "character varying(100)",
            maxLength: 100,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "text");

        migrationBuilder.AlterColumn<string>(
            name: "Description",
            schema: "dev",
            table: "Roles",
            type: "character varying(500)",
            maxLength: 500,
            nullable: true,
            oldClrType: typeof(string),
            oldType: "text",
            oldNullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "IpAddress",
            schema: "dev",
            table: "RefreshTokens",
            type: "character varying(64)",
            maxLength: 64,
            nullable: true,
            oldClrType: typeof(string),
            oldType: "text",
            oldNullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "DeviceInfo",
            schema: "dev",
            table: "RefreshTokens",
            type: "character varying(500)",
            maxLength: 500,
            nullable: true,
            oldClrType: typeof(string),
            oldType: "text",
            oldNullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "LastUsedAt",
            schema: "dev",
            table: "RefreshTokens",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ReplacedByTokenHash",
            schema: "dev",
            table: "RefreshTokens",
            type: "character varying(64)",
            maxLength: 64,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "RevocationReason",
            schema: "dev",
            table: "RefreshTokens",
            type: "character varying(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Role",
            schema: "dev",
            table: "RefreshTokens",
            type: "character varying(50)",
            maxLength: 50,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "TokenHash",
            schema: "dev",
            table: "RefreshTokens",
            type: "character varying(64)",
            maxLength: 64,
            nullable: false,
            defaultValue: "");

        migrationBuilder.CreateTable(
            name: "ComplianceNotices",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                IndustryId = table.Column<Guid>(type: "uuid", nullable: false),
                IssuedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                NoticeMessage = table.Column<string>(type: "text", nullable: false),
                Status = table.Column<string>(type: "text", nullable: false),
                IssuedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                ResolvedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ComplianceNotices", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "GeneratedReports",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ReportName = table.Column<string>(type: "text", nullable: false),
                ReportType = table.Column<string>(type: "text", nullable: false),
                ReportingPeriod = table.Column<string>(type: "text", nullable: false),
                State = table.Column<string>(type: "text", nullable: false),
                Sector = table.Column<string>(type: "text", nullable: false),
                FilePath = table.Column<string>(type: "text", nullable: false),
                Format = table.Column<string>(type: "text", nullable: false),
                GeneratedBy = table.Column<Guid>(type: "uuid", nullable: false),
                GeneratedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GeneratedReports", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "PasswordResetTokens",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                TokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UsedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                RevokedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                RevocationReason = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                IpAddress = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                UserAgent = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PasswordResetTokens", x => x.Id);
                table.ForeignKey(
                    name: "FK_PasswordResetTokens_Users_UserId",
                    column: x => x.UserId,
                    principalSchema: "dev",
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Users_Email",
            schema: "dev",
            table: "Users",
            column: "Email",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_UserRoles_UserId_RoleId",
            schema: "dev",
            table: "UserRoles",
            columns: new[] { "UserId", "RoleId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Roles_Name",
            schema: "dev",
            table: "Roles",
            column: "Name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_RefreshTokens_TokenHash",
            schema: "dev",
            table: "RefreshTokens",
            column: "TokenHash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_RefreshTokens_UserId_ExpiresAt",
            schema: "dev",
            table: "RefreshTokens",
            columns: new[] { "UserId", "ExpiresAt" });

        migrationBuilder.CreateIndex(
            name: "IX_PasswordResetTokens_TokenHash",
            schema: "dev",
            table: "PasswordResetTokens",
            column: "TokenHash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_PasswordResetTokens_UserId_ExpiresAt",
            schema: "dev",
            table: "PasswordResetTokens",
            columns: new[] { "UserId", "ExpiresAt" });

        migrationBuilder.AddForeignKey(
            name: "FK_RefreshTokens_Users_UserId",
            schema: "dev",
            table: "RefreshTokens",
            column: "UserId",
            principalSchema: "dev",
            principalTable: "Users",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_UserRoles_Roles_RoleId",
            schema: "dev",
            table: "UserRoles",
            column: "RoleId",
            principalSchema: "dev",
            principalTable: "Roles",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_UserRoles_Users_UserId",
            schema: "dev",
            table: "UserRoles",
            column: "UserId",
            principalSchema: "dev",
            principalTable: "Users",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_RefreshTokens_Users_UserId",
            schema: "dev",
            table: "RefreshTokens");

        migrationBuilder.DropForeignKey(
            name: "FK_UserRoles_Roles_RoleId",
            schema: "dev",
            table: "UserRoles");

        migrationBuilder.DropForeignKey(
            name: "FK_UserRoles_Users_UserId",
            schema: "dev",
            table: "UserRoles");

        migrationBuilder.DropTable(
            name: "ComplianceNotices",
            schema: "dev");

        migrationBuilder.DropTable(
            name: "GeneratedReports",
            schema: "dev");

        migrationBuilder.DropTable(
            name: "PasswordResetTokens",
            schema: "dev");

        migrationBuilder.DropIndex(
            name: "IX_Users_Email",
            schema: "dev",
            table: "Users");

        migrationBuilder.DropIndex(
            name: "IX_UserRoles_UserId_RoleId",
            schema: "dev",
            table: "UserRoles");

        migrationBuilder.DropIndex(
            name: "IX_Roles_Name",
            schema: "dev",
            table: "Roles");

        migrationBuilder.DropIndex(
            name: "IX_RefreshTokens_TokenHash",
            schema: "dev",
            table: "RefreshTokens");

        migrationBuilder.DropIndex(
            name: "IX_RefreshTokens_UserId_ExpiresAt",
            schema: "dev",
            table: "RefreshTokens");

        migrationBuilder.DropColumn(
            name: "Version",
            schema: "dev",
            table: "WasteInventories");

        migrationBuilder.DropColumn(
            name: "FailedLoginAttempts",
            schema: "dev",
            table: "Users");

        migrationBuilder.DropColumn(
            name: "LastFailedLoginAt",
            schema: "dev",
            table: "Users");

        migrationBuilder.DropColumn(
            name: "LockoutEnd",
            schema: "dev",
            table: "Users");

        migrationBuilder.DropColumn(
            name: "LastUsedAt",
            schema: "dev",
            table: "RefreshTokens");

        migrationBuilder.DropColumn(
            name: "ReplacedByTokenHash",
            schema: "dev",
            table: "RefreshTokens");

        migrationBuilder.DropColumn(
            name: "RevocationReason",
            schema: "dev",
            table: "RefreshTokens");

        migrationBuilder.DropColumn(
            name: "Role",
            schema: "dev",
            table: "RefreshTokens");

        migrationBuilder.DropColumn(
            name: "TokenHash",
            schema: "dev",
            table: "RefreshTokens");

        migrationBuilder.AlterColumn<string>(
            name: "Phone",
            schema: "dev",
            table: "Users",
            type: "text",
            nullable: true,
            oldClrType: typeof(string),
            oldType: "character varying(30)",
            oldMaxLength: 30,
            oldNullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "PasswordHash",
            schema: "dev",
            table: "Users",
            type: "text",
            nullable: false,
            oldClrType: typeof(string),
            oldType: "character varying(1000)",
            oldMaxLength: 1000);

        migrationBuilder.AlterColumn<string>(
            name: "LastName",
            schema: "dev",
            table: "Users",
            type: "text",
            nullable: false,
            oldClrType: typeof(string),
            oldType: "character varying(100)",
            oldMaxLength: 100);

        migrationBuilder.AlterColumn<string>(
            name: "FirstName",
            schema: "dev",
            table: "Users",
            type: "text",
            nullable: false,
            oldClrType: typeof(string),
            oldType: "character varying(100)",
            oldMaxLength: 100);

        migrationBuilder.AlterColumn<string>(
            name: "Email",
            schema: "dev",
            table: "Users",
            type: "text",
            nullable: false,
            oldClrType: typeof(string),
            oldType: "character varying(320)",
            oldMaxLength: 320);

        migrationBuilder.AlterColumn<string>(
            name: "Name",
            schema: "dev",
            table: "Roles",
            type: "text",
            nullable: false,
            oldClrType: typeof(string),
            oldType: "character varying(50)",
            oldMaxLength: 50);

        migrationBuilder.AlterColumn<string>(
            name: "DisplayName",
            schema: "dev",
            table: "Roles",
            type: "text",
            nullable: false,
            oldClrType: typeof(string),
            oldType: "character varying(100)",
            oldMaxLength: 100);

        migrationBuilder.AlterColumn<string>(
            name: "Description",
            schema: "dev",
            table: "Roles",
            type: "text",
            nullable: true,
            oldClrType: typeof(string),
            oldType: "character varying(500)",
            oldMaxLength: 500,
            oldNullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "IpAddress",
            schema: "dev",
            table: "RefreshTokens",
            type: "text",
            nullable: true,
            oldClrType: typeof(string),
            oldType: "character varying(64)",
            oldMaxLength: 64,
            oldNullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "DeviceInfo",
            schema: "dev",
            table: "RefreshTokens",
            type: "text",
            nullable: true,
            oldClrType: typeof(string),
            oldType: "character varying(500)",
            oldMaxLength: 500,
            oldNullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Token",
            schema: "dev",
            table: "RefreshTokens",
            type: "text",
            nullable: false,
            defaultValue: "");

        migrationBuilder.CreateIndex(
            name: "IX_UserRoles_UserId",
            schema: "dev",
            table: "UserRoles",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_RefreshTokens_UserId",
            schema: "dev",
            table: "RefreshTokens",
            column: "UserId");

        migrationBuilder.AddForeignKey(
            name: "FK_RefreshTokens_Users_UserId",
            schema: "dev",
            table: "RefreshTokens",
            column: "UserId",
            principalSchema: "dev",
            principalTable: "Users",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_UserRoles_Roles_RoleId",
            schema: "dev",
            table: "UserRoles",
            column: "RoleId",
            principalSchema: "dev",
            principalTable: "Roles",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_UserRoles_Users_UserId",
            schema: "dev",
            table: "UserRoles",
            column: "UserId",
            principalSchema: "dev",
            principalTable: "Users",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    }
}
