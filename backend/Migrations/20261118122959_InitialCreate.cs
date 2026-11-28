using System;
using backend.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Migrations;

/// <inheritdoc />
[DbContext(typeof(ApplicationDbContext))]
[Migration("20261118122959_InitialCreate")]
public partial class _20261118122959_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "dev");

        migrationBuilder.CreateTable(
            name: "Locations",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Country = table.Column<string>(type: "text", nullable: false),
                State = table.Column<string>(type: "text", nullable: false),
                District = table.Column<string>(type: "text", nullable: true),
                City = table.Column<string>(type: "text", nullable: false),
                PostalCode = table.Column<string>(type: "text", nullable: true),
                Latitude = table.Column<decimal>(type: "numeric", nullable: true),
                Longitude = table.Column<decimal>(type: "numeric", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Locations", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Roles",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "text", nullable: false),
                DisplayName = table.Column<string>(type: "text", nullable: false),
                Description = table.Column<string>(type: "text", nullable: true),
                IsActive = table.Column<bool>(type: "boolean", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Roles", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Sectors",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "text", nullable: false),
                Description = table.Column<string>(type: "text", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Sectors", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Units",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Code = table.Column<string>(type: "text", nullable: false),
                Name = table.Column<string>(type: "text", nullable: false),
                Symbol = table.Column<string>(type: "text", nullable: true),
                IsActive = table.Column<bool>(type: "boolean", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Units", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "WasteCategories",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "text", nullable: false),
                Description = table.Column<string>(type: "text", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_WasteCategories", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Industries",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                CompanyName = table.Column<string>(type: "text", nullable: false),
                RegistrationId = table.Column<string>(type: "text", nullable: false),
                GSTIN = table.Column<string>(type: "text", nullable: false),
                CIN = table.Column<string>(type: "text", nullable: false),
                Email = table.Column<string>(type: "text", nullable: false),
                Phone = table.Column<string>(type: "text", nullable: false),
                Website = table.Column<string>(type: "text", nullable: true),
                RegisteredAddress = table.Column<string>(type: "text", nullable: false),
                FoundedYear = table.Column<int>(type: "integer", nullable: false),
                EmployeeCount = table.Column<int>(type: "integer", nullable: false),
                Status = table.Column<string>(type: "text", nullable: false),
                SectorId = table.Column<Guid>(type: "uuid", nullable: false),
                LogoUrl = table.Column<string>(type: "text", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Industries", x => x.Id);
                table.ForeignKey(
                    name: "FK_Industries_Sectors_SectorId",
                    column: x => x.SectorId,
                    principalSchema: "dev",
                    principalTable: "Sectors",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "WasteTypes",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WasteCategoryId = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "text", nullable: false),
                Description = table.Column<string>(type: "text", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_WasteTypes", x => x.Id);
                table.ForeignKey(
                    name: "FK_WasteTypes_WasteCategories_WasteCategoryId",
                    column: x => x.WasteCategoryId,
                    principalSchema: "dev",
                    principalTable: "WasteCategories",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ComplianceCertificates",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                IndustryId = table.Column<Guid>(type: "uuid", nullable: false),
                CertificateNumber = table.Column<string>(type: "text", nullable: false),
                CertificateName = table.Column<string>(type: "text", nullable: false),
                IssuingAuthority = table.Column<string>(type: "text", nullable: false),
                CertificateType = table.Column<string>(type: "text", nullable: false),
                IssueDate = table.Column<DateOnly>(type: "date", nullable: false),
                ExpiryDate = table.Column<DateOnly>(type: "date", nullable: false),
                FileUrl = table.Column<string>(type: "text", nullable: false),
                FileType = table.Column<string>(type: "text", nullable: false),
                Status = table.Column<string>(type: "text", nullable: false),
                RenewalReminderDays = table.Column<int>(type: "integer", nullable: false),
                Remarks = table.Column<string>(type: "text", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ComplianceCertificates", x => x.Id);
                table.ForeignKey(
                    name: "FK_ComplianceCertificates_Industries_IndustryId",
                    column: x => x.IndustryId,
                    principalSchema: "dev",
                    principalTable: "Industries",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ComplianceSubmissions",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                IndustryId = table.Column<Guid>(type: "uuid", nullable: false),
                SubmissionNumber = table.Column<string>(type: "text", nullable: false),
                SubmissionTitle = table.Column<string>(type: "text", nullable: false),
                SubmissionType = table.Column<string>(type: "text", nullable: false),
                ReportingPeriodStart = table.Column<DateOnly>(type: "date", nullable: false),
                ReportingPeriodEnd = table.Column<DateOnly>(type: "date", nullable: false),
                FileUrl = table.Column<string>(type: "text", nullable: false),
                SubmittedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                Status = table.Column<string>(type: "text", nullable: false),
                Remarks = table.Column<string>(type: "text", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ComplianceSubmissions", x => x.Id);
                table.ForeignKey(
                    name: "FK_ComplianceSubmissions_Industries_IndustryId",
                    column: x => x.IndustryId,
                    principalSchema: "dev",
                    principalTable: "Industries",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ESGProfiles",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                IndustryId = table.Column<Guid>(type: "uuid", nullable: false),
                ReportingYear = table.Column<int>(type: "integer", nullable: false),
                NetZeroTargetYear = table.Column<int>(type: "integer", nullable: true),
                WasteRecoveryTarget = table.Column<decimal>(type: "numeric", nullable: false),
                WasteRecoveryActual = table.Column<decimal>(type: "numeric", nullable: false),
                CarbonReductionTarget = table.Column<decimal>(type: "numeric", nullable: false),
                CarbonReductionActual = table.Column<decimal>(type: "numeric", nullable: false),
                RenewableEnergyTarget = table.Column<decimal>(type: "numeric", nullable: false),
                RenewableEnergyActual = table.Column<decimal>(type: "numeric", nullable: false),
                WaterRecyclingTarget = table.Column<decimal>(type: "numeric", nullable: false),
                WaterRecyclingActual = table.Column<decimal>(type: "numeric", nullable: false),
                Remarks = table.Column<string>(type: "text", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ESGProfiles", x => x.Id);
                table.ForeignKey(
                    name: "FK_ESGProfiles_Industries_IndustryId",
                    column: x => x.IndustryId,
                    principalSchema: "dev",
                    principalTable: "Industries",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "IndustryDocuments",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                IndustryId = table.Column<Guid>(type: "uuid", nullable: false),
                DocumentName = table.Column<string>(type: "text", nullable: false),
                DocumentType = table.Column<string>(type: "text", nullable: false),
                FileUrl = table.Column<string>(type: "text", nullable: false),
                FileType = table.Column<string>(type: "text", nullable: false),
                FileSize = table.Column<long>(type: "bigint", nullable: false),
                ExpiryDate = table.Column<DateOnly>(type: "date", nullable: true),
                Status = table.Column<string>(type: "text", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_IndustryDocuments", x => x.Id);
                table.ForeignKey(
                    name: "FK_IndustryDocuments_Industries_IndustryId",
                    column: x => x.IndustryId,
                    principalSchema: "dev",
                    principalTable: "Industries",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Plants",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                IndustryId = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "text", nullable: false),
                PlantCode = table.Column<string>(type: "text", nullable: false),
                PlantType = table.Column<string>(type: "text", nullable: false),
                Address = table.Column<string>(type: "text", nullable: false),
                AnnualCapacity = table.Column<decimal>(type: "numeric", nullable: false),
                EmployeeCount = table.Column<int>(type: "integer", nullable: false),
                Latitude = table.Column<decimal>(type: "numeric", nullable: true),
                Longitude = table.Column<decimal>(type: "numeric", nullable: true),
                IsPrimary = table.Column<bool>(type: "boolean", nullable: false),
                Status = table.Column<string>(type: "text", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Plants", x => x.Id);
                table.ForeignKey(
                    name: "FK_Plants_Industries_IndustryId",
                    column: x => x.IndustryId,
                    principalSchema: "dev",
                    principalTable: "Industries",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Users",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                IndustryId = table.Column<Guid>(type: "uuid", nullable: true),
                FirstName = table.Column<string>(type: "text", nullable: false),
                LastName = table.Column<string>(type: "text", nullable: false),
                Email = table.Column<string>(type: "text", nullable: false),
                Phone = table.Column<string>(type: "text", nullable: true),
                PasswordHash = table.Column<string>(type: "text", nullable: false),
                ProfileImageUrl = table.Column<string>(type: "text", nullable: true),
                IsActive = table.Column<bool>(type: "boolean", nullable: false),
                EmailVerified = table.Column<bool>(type: "boolean", nullable: false),
                LastLoginAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Users", x => x.Id);
                table.ForeignKey(
                    name: "FK_Users_Industries_IndustryId",
                    column: x => x.IndustryId,
                    principalSchema: "dev",
                    principalTable: "Industries",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "ContactPersons",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                IndustryId = table.Column<Guid>(type: "uuid", nullable: false),
                PlantId = table.Column<Guid>(type: "uuid", nullable: true),
                FullName = table.Column<string>(type: "text", nullable: false),
                Designation = table.Column<string>(type: "text", nullable: false),
                Email = table.Column<string>(type: "text", nullable: false),
                Phone = table.Column<string>(type: "text", nullable: false),
                IsPrimary = table.Column<bool>(type: "boolean", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ContactPersons", x => x.Id);
                table.ForeignKey(
                    name: "FK_ContactPersons_Industries_IndustryId",
                    column: x => x.IndustryId,
                    principalSchema: "dev",
                    principalTable: "Industries",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_ContactPersons_Plants_PlantId",
                    column: x => x.PlantId,
                    principalSchema: "dev",
                    principalTable: "Plants",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "WasteInventories",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                PlantId = table.Column<Guid>(type: "uuid", nullable: false),
                WasteTypeId = table.Column<Guid>(type: "uuid", nullable: false),
                UnitId = table.Column<Guid>(type: "uuid", nullable: false),
                Quantity = table.Column<decimal>(type: "numeric", nullable: false),
                ReservedQuantity = table.Column<decimal>(type: "numeric", nullable: false),
                AvailableQuantity = table.Column<decimal>(type: "numeric", nullable: false),
                PricePerUnit = table.Column<decimal>(type: "numeric", nullable: false),
                AvailableFrom = table.Column<DateOnly>(type: "date", nullable: false),
                Classification = table.Column<string>(type: "text", nullable: false),
                InventoryCode = table.Column<string>(type: "text", nullable: false),
                Status = table.Column<string>(type: "text", nullable: false),
                Description = table.Column<string>(type: "text", nullable: true),
                StorageLocation = table.Column<string>(type: "text", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_WasteInventories", x => x.Id);
                table.ForeignKey(
                    name: "FK_WasteInventories_Plants_PlantId",
                    column: x => x.PlantId,
                    principalSchema: "dev",
                    principalTable: "Plants",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_WasteInventories_Units_UnitId",
                    column: x => x.UnitId,
                    principalSchema: "dev",
                    principalTable: "Units",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_WasteInventories_WasteTypes_WasteTypeId",
                    column: x => x.WasteTypeId,
                    principalSchema: "dev",
                    principalTable: "WasteTypes",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AuditLogs",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: true),
                UserName = table.Column<string>(type: "text", nullable: true),
                UserEmail = table.Column<string>(type: "text", nullable: true),
                Module = table.Column<string>(type: "text", nullable: false),
                EntityName = table.Column<string>(type: "text", nullable: false),
                EntityId = table.Column<Guid>(type: "uuid", nullable: true),
                Action = table.Column<string>(type: "text", nullable: false),
                Severity = table.Column<string>(type: "text", nullable: false),
                Description = table.Column<string>(type: "text", nullable: false),
                OldValuesJson = table.Column<string>(type: "text", nullable: true),
                NewValuesJson = table.Column<string>(type: "text", nullable: true),
                ChangedColumnsJson = table.Column<string>(type: "text", nullable: true),
                IpAddress = table.Column<string>(type: "text", nullable: true),
                UserAgent = table.Column<string>(type: "text", nullable: true),
                CorrelationId = table.Column<string>(type: "text", nullable: true),
                DurationMs = table.Column<long>(type: "bigint", nullable: true),
                IsSuccess = table.Column<bool>(type: "boolean", nullable: false),
                ErrorMessage = table.Column<string>(type: "text", nullable: true),
                EventTimestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AuditLogs", x => x.Id);
                table.ForeignKey(
                    name: "FK_AuditLogs_Users_UserId",
                    column: x => x.UserId,
                    principalSchema: "dev",
                    principalTable: "Users",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "ComplianceReviews",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ComplianceSubmissionId = table.Column<Guid>(type: "uuid", nullable: false),
                ReviewerUserId = table.Column<Guid>(type: "uuid", nullable: false),
                ReviewerId = table.Column<Guid>(type: "uuid", nullable: false),
                ReviewDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                ReviewStatus = table.Column<string>(type: "text", nullable: false),
                Comments = table.Column<string>(type: "text", nullable: false),
                RiskLevel = table.Column<string>(type: "text", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ComplianceReviews", x => x.Id);
                table.ForeignKey(
                    name: "FK_ComplianceReviews_ComplianceSubmissions_ComplianceSubmissio~",
                    column: x => x.ComplianceSubmissionId,
                    principalSchema: "dev",
                    principalTable: "ComplianceSubmissions",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_ComplianceReviews_Users_ReviewerId",
                    column: x => x.ReviewerId,
                    principalSchema: "dev",
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "NotificationPreferences",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                NotificationType = table.Column<string>(type: "text", nullable: false),
                InAppEnabled = table.Column<bool>(type: "boolean", nullable: false),
                EmailEnabled = table.Column<bool>(type: "boolean", nullable: false),
                SmsEnabled = table.Column<bool>(type: "boolean", nullable: false),
                PushEnabled = table.Column<bool>(type: "boolean", nullable: false),
                TeamsEnabled = table.Column<bool>(type: "boolean", nullable: false),
                MinimumPriority = table.Column<string>(type: "text", nullable: false),
                IsEnabled = table.Column<bool>(type: "boolean", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_NotificationPreferences", x => x.Id);
                table.ForeignKey(
                    name: "FK_NotificationPreferences_Users_UserId",
                    column: x => x.UserId,
                    principalSchema: "dev",
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Notifications",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                NotificationNumber = table.Column<string>(type: "text", nullable: false),
                Category = table.Column<string>(type: "text", nullable: false),
                Title = table.Column<string>(type: "text", nullable: false),
                Message = table.Column<string>(type: "text", nullable: false),
                Severity = table.Column<string>(type: "text", nullable: false),
                Priority = table.Column<string>(type: "text", nullable: false),
                IsRead = table.Column<bool>(type: "boolean", nullable: false),
                ReadAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsArchived = table.Column<bool>(type: "boolean", nullable: false),
                ReferenceId = table.Column<Guid>(type: "uuid", nullable: true),
                ReferenceType = table.Column<string>(type: "text", nullable: true),
                ActionUrl = table.Column<string>(type: "text", nullable: true),
                IsExpired = table.Column<bool>(type: "boolean", nullable: false),
                ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                Channel = table.Column<string>(type: "text", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Notifications", x => x.Id);
                table.ForeignKey(
                    name: "FK_Notifications_Users_UserId",
                    column: x => x.UserId,
                    principalSchema: "dev",
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "RefreshTokens",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                Token = table.Column<string>(type: "text", nullable: false),
                ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                RevokedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                DeviceInfo = table.Column<string>(type: "text", nullable: true),
                IpAddress = table.Column<string>(type: "text", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RefreshTokens", x => x.Id);
                table.ForeignKey(
                    name: "FK_RefreshTokens_Users_UserId",
                    column: x => x.UserId,
                    principalSchema: "dev",
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "UserRoles",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                RoleId = table.Column<Guid>(type: "uuid", nullable: false),
                AssignedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                AssignedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserRoles", x => x.Id);
                table.ForeignKey(
                    name: "FK_UserRoles_Roles_RoleId",
                    column: x => x.RoleId,
                    principalSchema: "dev",
                    principalTable: "Roles",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_UserRoles_Users_UserId",
                    column: x => x.UserId,
                    principalSchema: "dev",
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "MarketplaceListings",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WasteInventoryId = table.Column<Guid>(type: "uuid", nullable: false),
                ListingCode = table.Column<string>(type: "text", nullable: false),
                Title = table.Column<string>(type: "text", nullable: false),
                Description = table.Column<string>(type: "text", nullable: false),
                AvailableQuantity = table.Column<decimal>(type: "numeric", nullable: false),
                ReservedQuantity = table.Column<decimal>(type: "numeric", nullable: false),
                PricePerUnit = table.Column<decimal>(type: "numeric", nullable: false),
                MinimumOrderQuantity = table.Column<decimal>(type: "numeric", nullable: false),
                PublishDate = table.Column<DateOnly>(type: "date", nullable: false),
                ExpiryDate = table.Column<DateOnly>(type: "date", nullable: false),
                Status = table.Column<string>(type: "text", nullable: false),
                IsPublished = table.Column<bool>(type: "boolean", nullable: false),
                TotalViews = table.Column<int>(type: "integer", nullable: false),
                TotalInquiries = table.Column<int>(type: "integer", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MarketplaceListings", x => x.Id);
                table.ForeignKey(
                    name: "FK_MarketplaceListings_WasteInventories_WasteInventoryId",
                    column: x => x.WasteInventoryId,
                    principalSchema: "dev",
                    principalTable: "WasteInventories",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "MaterialPassports",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WasteInventoryId = table.Column<Guid>(type: "uuid", nullable: false),
                SourceProcess = table.Column<string>(type: "text", nullable: false),
                Composition = table.Column<string>(type: "text", nullable: false),
                PurityPercentage = table.Column<decimal>(type: "numeric", nullable: false),
                MoisturePercentage = table.Column<decimal>(type: "numeric", nullable: false),
                CarbonFootprint = table.Column<decimal>(type: "numeric", nullable: true),
                EnvironmentalImpact = table.Column<string>(type: "text", nullable: true),
                RecommendedUseCases = table.Column<string>(type: "text", nullable: true),
                HandlingInstructions = table.Column<string>(type: "text", nullable: true),
                StorageRequirements = table.Column<string>(type: "text", nullable: true),
                Remarks = table.Column<string>(type: "text", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MaterialPassports", x => x.Id);
                table.ForeignKey(
                    name: "FK_MaterialPassports_WasteInventories_WasteInventoryId",
                    column: x => x.WasteInventoryId,
                    principalSchema: "dev",
                    principalTable: "WasteInventories",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "WasteCertificates",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WasteInventoryId = table.Column<Guid>(type: "uuid", nullable: false),
                CertificateName = table.Column<string>(type: "text", nullable: false),
                CertificateNumber = table.Column<string>(type: "text", nullable: false),
                CertificateType = table.Column<string>(type: "text", nullable: false),
                LaboratoryName = table.Column<string>(type: "text", nullable: false),
                IssueDate = table.Column<DateOnly>(type: "date", nullable: false),
                ExpiryDate = table.Column<DateOnly>(type: "date", nullable: true),
                FileUrl = table.Column<string>(type: "text", nullable: false),
                FileType = table.Column<string>(type: "text", nullable: false),
                Status = table.Column<string>(type: "text", nullable: false),
                IsBuyerVisible = table.Column<bool>(type: "boolean", nullable: false),
                Remarks = table.Column<string>(type: "text", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_WasteCertificates", x => x.Id);
                table.ForeignKey(
                    name: "FK_WasteCertificates_WasteInventories_WasteInventoryId",
                    column: x => x.WasteInventoryId,
                    principalSchema: "dev",
                    principalTable: "WasteInventories",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "CorrectiveActions",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ComplianceReviewId = table.Column<Guid>(type: "uuid", nullable: false),
                ActionNumber = table.Column<string>(type: "text", nullable: false),
                Title = table.Column<string>(type: "text", nullable: false),
                Description = table.Column<string>(type: "text", nullable: false),
                DueDate = table.Column<DateOnly>(type: "date", nullable: false),
                ResolvedDate = table.Column<DateOnly>(type: "date", nullable: true),
                Status = table.Column<string>(type: "text", nullable: false),
                Severity = table.Column<string>(type: "text", nullable: false),
                ResolutionNotes = table.Column<string>(type: "text", nullable: true),
                EvidenceFileUrl = table.Column<string>(type: "text", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CorrectiveActions", x => x.Id);
                table.ForeignKey(
                    name: "FK_CorrectiveActions_ComplianceReviews_ComplianceReviewId",
                    column: x => x.ComplianceReviewId,
                    principalSchema: "dev",
                    principalTable: "ComplianceReviews",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ExchangeMatches",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                MarketplaceListingId = table.Column<Guid>(type: "uuid", nullable: false),
                TargetIndustryId = table.Column<Guid>(type: "uuid", nullable: false),
                CompatibilityScore = table.Column<decimal>(type: "numeric", nullable: false),
                DistanceKm = table.Column<decimal>(type: "numeric", nullable: false),
                EstimatedTransportCost = table.Column<decimal>(type: "numeric", nullable: false),
                EstimatedCarbonReduction = table.Column<decimal>(type: "numeric", nullable: true),
                RecommendationReason = table.Column<string>(type: "text", nullable: false),
                MatchConfidence = table.Column<string>(type: "text", nullable: false),
                Status = table.Column<string>(type: "text", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ExchangeMatches", x => x.Id);
                table.ForeignKey(
                    name: "FK_ExchangeMatches_Industries_TargetIndustryId",
                    column: x => x.TargetIndustryId,
                    principalSchema: "dev",
                    principalTable: "Industries",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_ExchangeMatches_MarketplaceListings_MarketplaceListingId",
                    column: x => x.MarketplaceListingId,
                    principalSchema: "dev",
                    principalTable: "MarketplaceListings",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "FavoriteListings",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                MarketplaceListingId = table.Column<Guid>(type: "uuid", nullable: false),
                FavoritedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_FavoriteListings", x => x.Id);
                table.ForeignKey(
                    name: "FK_FavoriteListings_MarketplaceListings_MarketplaceListingId",
                    column: x => x.MarketplaceListingId,
                    principalSchema: "dev",
                    principalTable: "MarketplaceListings",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_FavoriteListings_Users_UserId",
                    column: x => x.UserId,
                    principalSchema: "dev",
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "MarketplaceInquiries",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                MarketplaceListingId = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                CompanyName = table.Column<string>(type: "text", nullable: false),
                Message = table.Column<string>(type: "text", nullable: false),
                RequestedQuantity = table.Column<decimal>(type: "numeric", nullable: false),
                OfferedPricePerUnit = table.Column<decimal>(type: "numeric", nullable: true),
                Status = table.Column<string>(type: "text", nullable: false),
                InquiryDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MarketplaceInquiries", x => x.Id);
                table.ForeignKey(
                    name: "FK_MarketplaceInquiries_MarketplaceListings_MarketplaceListing~",
                    column: x => x.MarketplaceListingId,
                    principalSchema: "dev",
                    principalTable: "MarketplaceListings",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_MarketplaceInquiries_Users_UserId",
                    column: x => x.UserId,
                    principalSchema: "dev",
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "MarketplaceViews",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                MarketplaceListingId = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: true),
                IpAddress = table.Column<string>(type: "text", nullable: true),
                UserAgent = table.Column<string>(type: "text", nullable: true),
                Source = table.Column<string>(type: "text", nullable: true),
                ViewedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MarketplaceViews", x => x.Id);
                table.ForeignKey(
                    name: "FK_MarketplaceViews_MarketplaceListings_MarketplaceListingId",
                    column: x => x.MarketplaceListingId,
                    principalSchema: "dev",
                    principalTable: "MarketplaceListings",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_MarketplaceViews_Users_UserId",
                    column: x => x.UserId,
                    principalSchema: "dev",
                    principalTable: "Users",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "ExchangeProposals",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ExchangeMatchId = table.Column<Guid>(type: "uuid", nullable: false),
                SellerIndustryId = table.Column<Guid>(type: "uuid", nullable: false),
                BuyerIndustryId = table.Column<Guid>(type: "uuid", nullable: false),
                ProposedQuantity = table.Column<decimal>(type: "numeric", nullable: false),
                ProposedPricePerUnit = table.Column<decimal>(type: "numeric", nullable: false),
                ProposedTotalAmount = table.Column<decimal>(type: "numeric", nullable: false),
                ProposedDeliveryDate = table.Column<DateOnly>(type: "date", nullable: false),
                PaymentTerms = table.Column<string>(type: "text", nullable: false),
                TransportResponsibility = table.Column<string>(type: "text", nullable: false),
                Notes = table.Column<string>(type: "text", nullable: true),
                Status = table.Column<string>(type: "text", nullable: false),
                ExpiryDate = table.Column<DateOnly>(type: "date", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ExchangeProposals", x => x.Id);
                table.ForeignKey(
                    name: "FK_ExchangeProposals_ExchangeMatches_ExchangeMatchId",
                    column: x => x.ExchangeMatchId,
                    principalSchema: "dev",
                    principalTable: "ExchangeMatches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_ExchangeProposals_Industries_BuyerIndustryId",
                    column: x => x.BuyerIndustryId,
                    principalSchema: "dev",
                    principalTable: "Industries",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_ExchangeProposals_Industries_SellerIndustryId",
                    column: x => x.SellerIndustryId,
                    principalSchema: "dev",
                    principalTable: "Industries",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ExchangeAgreements",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ExchangeProposalId = table.Column<Guid>(type: "uuid", nullable: false),
                AgreementNumber = table.Column<string>(type: "text", nullable: false),
                EffectiveDate = table.Column<DateOnly>(type: "date", nullable: false),
                ExpiryDate = table.Column<DateOnly>(type: "date", nullable: true),
                ApprovedQuantity = table.Column<decimal>(type: "numeric", nullable: false),
                ApprovedPricePerUnit = table.Column<decimal>(type: "numeric", nullable: false),
                ContractValue = table.Column<decimal>(type: "numeric", nullable: false),
                AgreementDocumentUrl = table.Column<string>(type: "text", nullable: true),
                Status = table.Column<string>(type: "text", nullable: false),
                Remarks = table.Column<string>(type: "text", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ExchangeAgreements", x => x.Id);
                table.ForeignKey(
                    name: "FK_ExchangeAgreements_ExchangeProposals_ExchangeProposalId",
                    column: x => x.ExchangeProposalId,
                    principalSchema: "dev",
                    principalTable: "ExchangeProposals",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Transactions",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ExchangeAgreementId = table.Column<Guid>(type: "uuid", nullable: false),
                TransactionNumber = table.Column<string>(type: "text", nullable: false),
                SellerIndustryId = table.Column<Guid>(type: "uuid", nullable: false),
                BuyerIndustryId = table.Column<Guid>(type: "uuid", nullable: false),
                Quantity = table.Column<decimal>(type: "numeric", nullable: false),
                PricePerUnit = table.Column<decimal>(type: "numeric", nullable: false),
                TotalAmount = table.Column<decimal>(type: "numeric", nullable: false),
                DeliveryDate = table.Column<DateOnly>(type: "date", nullable: false),
                PaymentTerms = table.Column<string>(type: "text", nullable: false),
                TransportResponsibility = table.Column<string>(type: "text", nullable: false),
                Status = table.Column<string>(type: "text", nullable: false),
                CompletedDate = table.Column<DateOnly>(type: "date", nullable: true),
                Remarks = table.Column<string>(type: "text", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Transactions", x => x.Id);
                table.ForeignKey(
                    name: "FK_Transactions_ExchangeAgreements_ExchangeAgreementId",
                    column: x => x.ExchangeAgreementId,
                    principalSchema: "dev",
                    principalTable: "ExchangeAgreements",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_Transactions_Industries_BuyerIndustryId",
                    column: x => x.BuyerIndustryId,
                    principalSchema: "dev",
                    principalTable: "Industries",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_Transactions_Industries_SellerIndustryId",
                    column: x => x.SellerIndustryId,
                    principalSchema: "dev",
                    principalTable: "Industries",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Payments",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                TransactionId = table.Column<Guid>(type: "uuid", nullable: false),
                PaymentReference = table.Column<string>(type: "text", nullable: false),
                Amount = table.Column<decimal>(type: "numeric", nullable: false),
                PaymentDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                PaymentMethod = table.Column<string>(type: "text", nullable: false),
                PaymentType = table.Column<string>(type: "text", nullable: false),
                Status = table.Column<string>(type: "text", nullable: false),
                Remarks = table.Column<string>(type: "text", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Payments", x => x.Id);
                table.ForeignKey(
                    name: "FK_Payments_Transactions_TransactionId",
                    column: x => x.TransactionId,
                    principalSchema: "dev",
                    principalTable: "Transactions",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Shipments",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                TransactionId = table.Column<Guid>(type: "uuid", nullable: false),
                ShipmentNumber = table.Column<string>(type: "text", nullable: false),
                TransporterName = table.Column<string>(type: "text", nullable: false),
                VehicleNumber = table.Column<string>(type: "text", nullable: false),
                DriverName = table.Column<string>(type: "text", nullable: false),
                DriverPhone = table.Column<string>(type: "text", nullable: false),
                Quantity = table.Column<decimal>(type: "numeric", nullable: false),
                DispatchDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                EstimatedArrival = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                ActualArrival = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CurrentLocation = table.Column<string>(type: "text", nullable: true),
                Status = table.Column<string>(type: "text", nullable: false),
                TrackingUrl = table.Column<string>(type: "text", nullable: true),
                Remarks = table.Column<string>(type: "text", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Shipments", x => x.Id);
                table.ForeignKey(
                    name: "FK_Shipments_Transactions_TransactionId",
                    column: x => x.TransactionId,
                    principalSchema: "dev",
                    principalTable: "Transactions",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "TransactionDocuments",
            schema: "dev",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                TransactionId = table.Column<Guid>(type: "uuid", nullable: false),
                DocumentNumber = table.Column<string>(type: "text", nullable: false),
                DocumentName = table.Column<string>(type: "text", nullable: false),
                DocumentType = table.Column<string>(type: "text", nullable: false),
                FileUrl = table.Column<string>(type: "text", nullable: false),
                FileType = table.Column<string>(type: "text", nullable: false),
                FileSize = table.Column<long>(type: "bigint", nullable: false),
                IssueDate = table.Column<DateOnly>(type: "date", nullable: true),
                ExpiryDate = table.Column<DateOnly>(type: "date", nullable: true),
                Status = table.Column<string>(type: "text", nullable: false),
                Remarks = table.Column<string>(type: "text", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TransactionDocuments", x => x.Id);
                table.ForeignKey(
                    name: "FK_TransactionDocuments_Transactions_TransactionId",
                    column: x => x.TransactionId,
                    principalSchema: "dev",
                    principalTable: "Transactions",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AuditLogs_UserId",
            schema: "dev",
            table: "AuditLogs",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_ComplianceCertificates_IndustryId",
            schema: "dev",
            table: "ComplianceCertificates",
            column: "IndustryId");

        migrationBuilder.CreateIndex(
            name: "IX_ComplianceReviews_ComplianceSubmissionId",
            schema: "dev",
            table: "ComplianceReviews",
            column: "ComplianceSubmissionId");

        migrationBuilder.CreateIndex(
            name: "IX_ComplianceReviews_ReviewerId",
            schema: "dev",
            table: "ComplianceReviews",
            column: "ReviewerId");

        migrationBuilder.CreateIndex(
            name: "IX_ComplianceSubmissions_IndustryId",
            schema: "dev",
            table: "ComplianceSubmissions",
            column: "IndustryId");

        migrationBuilder.CreateIndex(
            name: "IX_ContactPersons_IndustryId",
            schema: "dev",
            table: "ContactPersons",
            column: "IndustryId");

        migrationBuilder.CreateIndex(
            name: "IX_ContactPersons_PlantId",
            schema: "dev",
            table: "ContactPersons",
            column: "PlantId");

        migrationBuilder.CreateIndex(
            name: "IX_CorrectiveActions_ComplianceReviewId",
            schema: "dev",
            table: "CorrectiveActions",
            column: "ComplianceReviewId");

        migrationBuilder.CreateIndex(
            name: "IX_ESGProfiles_IndustryId",
            schema: "dev",
            table: "ESGProfiles",
            column: "IndustryId");

        migrationBuilder.CreateIndex(
            name: "IX_ExchangeAgreements_ExchangeProposalId",
            schema: "dev",
            table: "ExchangeAgreements",
            column: "ExchangeProposalId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ExchangeMatches_MarketplaceListingId",
            schema: "dev",
            table: "ExchangeMatches",
            column: "MarketplaceListingId");

        migrationBuilder.CreateIndex(
            name: "IX_ExchangeMatches_TargetIndustryId",
            schema: "dev",
            table: "ExchangeMatches",
            column: "TargetIndustryId");

        migrationBuilder.CreateIndex(
            name: "IX_ExchangeProposals_BuyerIndustryId",
            schema: "dev",
            table: "ExchangeProposals",
            column: "BuyerIndustryId");

        migrationBuilder.CreateIndex(
            name: "IX_ExchangeProposals_ExchangeMatchId",
            schema: "dev",
            table: "ExchangeProposals",
            column: "ExchangeMatchId");

        migrationBuilder.CreateIndex(
            name: "IX_ExchangeProposals_SellerIndustryId",
            schema: "dev",
            table: "ExchangeProposals",
            column: "SellerIndustryId");

        migrationBuilder.CreateIndex(
            name: "IX_FavoriteListings_MarketplaceListingId",
            schema: "dev",
            table: "FavoriteListings",
            column: "MarketplaceListingId");

        migrationBuilder.CreateIndex(
            name: "IX_FavoriteListings_UserId",
            schema: "dev",
            table: "FavoriteListings",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_Industries_SectorId",
            schema: "dev",
            table: "Industries",
            column: "SectorId");

        migrationBuilder.CreateIndex(
            name: "IX_IndustryDocuments_IndustryId",
            schema: "dev",
            table: "IndustryDocuments",
            column: "IndustryId");

        migrationBuilder.CreateIndex(
            name: "IX_MarketplaceInquiries_MarketplaceListingId",
            schema: "dev",
            table: "MarketplaceInquiries",
            column: "MarketplaceListingId");

        migrationBuilder.CreateIndex(
            name: "IX_MarketplaceInquiries_UserId",
            schema: "dev",
            table: "MarketplaceInquiries",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_MarketplaceListings_WasteInventoryId",
            schema: "dev",
            table: "MarketplaceListings",
            column: "WasteInventoryId");

        migrationBuilder.CreateIndex(
            name: "IX_MarketplaceViews_MarketplaceListingId",
            schema: "dev",
            table: "MarketplaceViews",
            column: "MarketplaceListingId");

        migrationBuilder.CreateIndex(
            name: "IX_MarketplaceViews_UserId",
            schema: "dev",
            table: "MarketplaceViews",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_MaterialPassports_WasteInventoryId",
            schema: "dev",
            table: "MaterialPassports",
            column: "WasteInventoryId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_NotificationPreferences_UserId",
            schema: "dev",
            table: "NotificationPreferences",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_Notifications_UserId",
            schema: "dev",
            table: "Notifications",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_Payments_TransactionId",
            schema: "dev",
            table: "Payments",
            column: "TransactionId");

        migrationBuilder.CreateIndex(
            name: "IX_Plants_IndustryId",
            schema: "dev",
            table: "Plants",
            column: "IndustryId");

        migrationBuilder.CreateIndex(
            name: "IX_RefreshTokens_UserId",
            schema: "dev",
            table: "RefreshTokens",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_Shipments_TransactionId",
            schema: "dev",
            table: "Shipments",
            column: "TransactionId");

        migrationBuilder.CreateIndex(
            name: "IX_TransactionDocuments_TransactionId",
            schema: "dev",
            table: "TransactionDocuments",
            column: "TransactionId");

        migrationBuilder.CreateIndex(
            name: "IX_Transactions_BuyerIndustryId",
            schema: "dev",
            table: "Transactions",
            column: "BuyerIndustryId");

        migrationBuilder.CreateIndex(
            name: "IX_Transactions_ExchangeAgreementId",
            schema: "dev",
            table: "Transactions",
            column: "ExchangeAgreementId");

        migrationBuilder.CreateIndex(
            name: "IX_Transactions_SellerIndustryId",
            schema: "dev",
            table: "Transactions",
            column: "SellerIndustryId");

        migrationBuilder.CreateIndex(
            name: "IX_UserRoles_RoleId",
            schema: "dev",
            table: "UserRoles",
            column: "RoleId");

        migrationBuilder.CreateIndex(
            name: "IX_UserRoles_UserId",
            schema: "dev",
            table: "UserRoles",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_Users_IndustryId",
            schema: "dev",
            table: "Users",
            column: "IndustryId");

        migrationBuilder.CreateIndex(
            name: "IX_WasteCertificates_WasteInventoryId",
            schema: "dev",
            table: "WasteCertificates",
            column: "WasteInventoryId");

        migrationBuilder.CreateIndex(
            name: "IX_WasteInventories_PlantId",
            schema: "dev",
            table: "WasteInventories",
            column: "PlantId");

        migrationBuilder.CreateIndex(
            name: "IX_WasteInventories_UnitId",
            schema: "dev",
            table: "WasteInventories",
            column: "UnitId");

        migrationBuilder.CreateIndex(
            name: "IX_WasteInventories_WasteTypeId",
            schema: "dev",
            table: "WasteInventories",
            column: "WasteTypeId");

        migrationBuilder.CreateIndex(
            name: "IX_WasteTypes_WasteCategoryId",
            schema: "dev",
            table: "WasteTypes",
            column: "WasteCategoryId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AuditLogs",
            schema: "dev");

        migrationBuilder.DropTable(
            name: "ComplianceCertificates",
            schema: "dev");

        migrationBuilder.DropTable(
            name: "ContactPersons",
            schema: "dev");

        migrationBuilder.DropTable(
            name: "CorrectiveActions",
            schema: "dev");

        migrationBuilder.DropTable(
            name: "ESGProfiles",
            schema: "dev");

        migrationBuilder.DropTable(
            name: "FavoriteListings",
            schema: "dev");

        migrationBuilder.DropTable(
            name: "IndustryDocuments",
            schema: "dev");

        migrationBuilder.DropTable(
            name: "Locations",
            schema: "dev");

        migrationBuilder.DropTable(
            name: "MarketplaceInquiries",
            schema: "dev");

        migrationBuilder.DropTable(
            name: "MarketplaceViews",
            schema: "dev");

        migrationBuilder.DropTable(
            name: "MaterialPassports",
            schema: "dev");

        migrationBuilder.DropTable(
            name: "NotificationPreferences",
            schema: "dev");

        migrationBuilder.DropTable(
            name: "Notifications",
            schema: "dev");

        migrationBuilder.DropTable(
            name: "Payments",
            schema: "dev");

        migrationBuilder.DropTable(
            name: "RefreshTokens",
            schema: "dev");

        migrationBuilder.DropTable(
            name: "Shipments",
            schema: "dev");

        migrationBuilder.DropTable(
            name: "TransactionDocuments",
            schema: "dev");

        migrationBuilder.DropTable(
            name: "UserRoles",
            schema: "dev");

        migrationBuilder.DropTable(
            name: "WasteCertificates",
            schema: "dev");

        migrationBuilder.DropTable(
            name: "ComplianceReviews",
            schema: "dev");

        migrationBuilder.DropTable(
            name: "Transactions",
            schema: "dev");

        migrationBuilder.DropTable(
            name: "Roles",
            schema: "dev");

        migrationBuilder.DropTable(
            name: "ComplianceSubmissions",
            schema: "dev");

        migrationBuilder.DropTable(
            name: "Users",
            schema: "dev");

        migrationBuilder.DropTable(
            name: "ExchangeAgreements",
            schema: "dev");

        migrationBuilder.DropTable(
            name: "ExchangeProposals",
            schema: "dev");

        migrationBuilder.DropTable(
            name: "ExchangeMatches",
            schema: "dev");

        migrationBuilder.DropTable(
            name: "MarketplaceListings",
            schema: "dev");

        migrationBuilder.DropTable(
            name: "WasteInventories",
            schema: "dev");

        migrationBuilder.DropTable(
            name: "Plants",
            schema: "dev");

        migrationBuilder.DropTable(
            name: "Units",
            schema: "dev");

        migrationBuilder.DropTable(
            name: "WasteTypes",
            schema: "dev");

        migrationBuilder.DropTable(
            name: "Industries",
            schema: "dev");

        migrationBuilder.DropTable(
            name: "WasteCategories",
            schema: "dev");

        migrationBuilder.DropTable(
            name: "Sectors",
            schema: "dev");
    }
}
