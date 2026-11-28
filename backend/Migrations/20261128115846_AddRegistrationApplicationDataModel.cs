using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Migrations;

/// <inheritdoc />
public partial class _20261128115846_AddRegistrationApplicationDataModel : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "RegistrationApplications",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ApplicationReference = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                TrackingSecretHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                CompanyName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                GSTIN = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                CIN = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                Email = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: false),
                Phone = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                Website = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                RegisteredAddress = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                FoundedYear = table.Column<int>(type: "integer", nullable: false),
                EmployeeCount = table.Column<int>(type: "integer", nullable: false),
                SectorId = table.Column<Guid>(type: "uuid", nullable: false),
                PrimaryPlantName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                PrimaryPlantCode = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                PrimaryPlantType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                PrimaryPlantAddress = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                PrimaryPlantAnnualCapacity = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                PrimaryPlantEmployeeCount = table.Column<int>(type: "integer", nullable: false),
                PrimaryPlantLatitude = table.Column<decimal>(type: "numeric(10,7)", precision: 10, scale: 7, nullable: true),
                PrimaryPlantLongitude = table.Column<decimal>(type: "numeric(10,7)", precision: 10, scale: 7, nullable: true),
                PrimaryContactName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                PrimaryContactDesignation = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                PrimaryContactEmail = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: false),
                PrimaryContactPhone = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                ApprovedIndustryId = table.Column<Guid>(type: "uuid", nullable: true),
                ReviewStartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                DecisionAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RegistrationApplications", x => x.Id);
                table.ForeignKey(
                    name: "FK_RegistrationApplications_Industries_ApprovedIndustryId",
                    column: x => x.ApprovedIndustryId,
                    principalSchema: "dev",
                    principalTable: "Industries",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_RegistrationApplications_Sectors_SectorId",
                    column: x => x.SectorId,
                    principalSchema: "dev",
                    principalTable: "Sectors",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "RegistrationApplicationStatusHistory",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                RegistrationApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                PreviousStatus = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                NewStatus = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                ApplicantVisibleRemarks = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                ChangedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RegistrationApplicationStatusHistory", x => x.Id);
                table.ForeignKey(
                    name: "FK_RegistrationApplicationStatusHistory_RegistrationApplicatio~",
                    column: x => x.RegistrationApplicationId,
                    principalSchema: "dev",
                    principalTable: "RegistrationApplications",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_RegistrationApplicationStatusHistory_Users_ChangedByUserId",
                    column: x => x.ChangedByUserId,
                    principalSchema: "dev",
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "RegistrationInformationRequests",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                RegistrationApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                RequestDetails = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                ApplicantResponse = table.Column<string>(type: "character varying(10000)", maxLength: 10000, nullable: true),
                RespondedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                RequestedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RegistrationInformationRequests", x => x.Id);
                table.ForeignKey(
                    name: "FK_RegistrationInformationRequests_RegistrationApplications_Re~",
                    column: x => x.RegistrationApplicationId,
                    principalSchema: "dev",
                    principalTable: "RegistrationApplications",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_RegistrationInformationRequests_Users_RequestedByUserId",
                    column: x => x.RequestedByUserId,
                    principalSchema: "dev",
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_RegistrationApplications_ApplicationReference",
            schema: "dev",
            table: "RegistrationApplications",
            column: "ApplicationReference",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_RegistrationApplications_ApprovedIndustryId",
            schema: "dev",
            table: "RegistrationApplications",
            column: "ApprovedIndustryId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_RegistrationApplications_CIN",
            schema: "dev",
            table: "RegistrationApplications",
            column: "CIN");

        migrationBuilder.CreateIndex(
            name: "IX_RegistrationApplications_GSTIN",
            schema: "dev",
            table: "RegistrationApplications",
            column: "GSTIN");

        migrationBuilder.CreateIndex(
            name: "IX_RegistrationApplications_SectorId",
            schema: "dev",
            table: "RegistrationApplications",
            column: "SectorId");

        migrationBuilder.CreateIndex(
            name: "IX_RegistrationApplications_Status_SectorId",
            schema: "dev",
            table: "RegistrationApplications",
            columns: new[] { "Status", "SectorId" });

        migrationBuilder.CreateIndex(
            name: "IX_RegistrationApplications_TrackingSecretHash",
            schema: "dev",
            table: "RegistrationApplications",
            column: "TrackingSecretHash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_RegistrationApplicationStatusHistory_ChangedByUserId",
            schema: "dev",
            table: "RegistrationApplicationStatusHistory",
            column: "ChangedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_RegistrationApplicationStatusHistory_RegistrationApplicatio~",
            schema: "dev",
            table: "RegistrationApplicationStatusHistory",
            columns: new[] { "RegistrationApplicationId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_RegistrationInformationRequests_RegistrationApplicationId_S~",
            schema: "dev",
            table: "RegistrationInformationRequests",
            columns: new[] { "RegistrationApplicationId", "Status" });

        migrationBuilder.CreateIndex(
            name: "IX_RegistrationInformationRequests_RequestedByUserId",
            schema: "dev",
            table: "RegistrationInformationRequests",
            column: "RequestedByUserId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "RegistrationApplicationStatusHistory",
            schema: "dev");

        migrationBuilder.DropTable(
            name: "RegistrationInformationRequests",
            schema: "dev");

        migrationBuilder.DropTable(
            name: "RegistrationApplications",
            schema: "dev");
    }
}
