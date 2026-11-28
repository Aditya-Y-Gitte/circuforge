using backend.Data;
using backend.DTOs.Storage;
using backend.DTOs.WasteCertificates;
using backend.Models.Industries;
using backend.Models.Waste;
using backend.Services.Infrastructure;
using backend.Services.Storage;
using backend.Services.Waste;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Circuforge.Authorization.Tests;

public sealed class WasteCertificateServiceTests
{
    [Fact]
    public async Task Industry_can_upload_and_download_its_inventory_certificate()
    {
        var industryId = Guid.NewGuid();
        var inventoryId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var db = new ApplicationDbContext(options);
        var industry = new Industry
        {
            Id = industryId,
            CompanyName = "Test industry",
            RegistrationId = "IND-TEST",
            CreatedAt = DateTime.UtcNow
        };
        var plant = new Plant
        {
            Id = Guid.NewGuid(),
            IndustryId = industryId,
            Industry = industry,
            Name = "Test plant",
            PlantCode = "PLT-TEST",
            PlantType = "Manufacturing",
            Address = "Test address",
            AnnualCapacity = 1,
            Status = "Active",
            CreatedAt = DateTime.UtcNow
        };
        industry.Plants.Add(plant);
        var inventory = new WasteInventory
        {
            Id = inventoryId,
            PlantId = plant.Id,
            Plant = plant,
            InventoryCode = "INV-TEST",
            Classification = "Non-Hazardous",
            Status = "Available",
            CreatedAt = DateTime.UtcNow
        };
        await db.AddAsync(industry);
        await db.AddAsync(plant);
        await db.AddAsync(inventory);
        await db.SaveChangesAsync();

        var storage = new FakeFileStorageService();
        var service = new WasteCertificateService(
            db,
            storage,
            new FakeCurrentUserService(userId, industryId),
            new FakeDateTimeProvider(new DateTime(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc)));
        await using var uploadStream = new MemoryStream(new byte[] { 1, 2, 3 });
        var request = new UploadWasteCertificateDto
        {
            CertificateName = "Quality report",
            CertificateNumber = "CERT-001",
            CertificateType = "Lab Report",
            LaboratoryName = "Test laboratory",
            IssueDate = new DateOnly(2026, 1, 1),
            ExpiryDate = new DateOnly(2027, 1, 1),
            File = new FormFile(uploadStream, 0, uploadStream.Length, "File", "quality.pdf")
            {
                Headers = new HeaderDictionary(),
                ContentType = "application/pdf"
            }
        };

        var uploaded = await service.UploadForCurrentIndustryAsync(inventoryId, request);
        var persisted = await db.WasteCertificates.SingleAsync();
        using var downloaded = await service.OpenVisibleAsync(uploaded.Id);

        Assert.Equal(persisted.Id, uploaded.Id);
        Assert.Equal("Valid", persisted.Status);
        Assert.Equal("/api/waste/certificates/" + uploaded.Id + "/download", uploaded.FileUrl);
        Assert.Equal("Quality report.pdf", downloaded.DownloadFileName);
        Assert.Equal(1, storage.UploadCount);
        Assert.Equal(1, storage.OpenCount);
    }

    private sealed class FakeCurrentUserService(Guid userId, Guid industryId)
        : ICurrentUserService
    {
        public bool IsAuthenticated => true;
        public Guid UserId => userId;
        public string Email => "industry@example.test";
        public string Role => "ORGANIZATION_ADMIN";
        public Guid? IndustryId => industryId;
    }

    private sealed class FakeDateTimeProvider(DateTime utcNow)
        : IDateTimeProvider
    {
        public DateTime UtcNow => utcNow;
    }

    private sealed class FakeFileStorageService : IFileStorageService
    {
        public int UploadCount { get; private set; }
        public int OpenCount { get; private set; }

        public Task<StoredFileDto> UploadAsync(
            IFormFile file,
            string folder,
            CancellationToken cancellationToken = default)
        {
            UploadCount++;
            return Task.FromResult(new StoredFileDto
            {
                StorageKey = $"{folder}/quality.pdf",
                OriginalFileName = file.FileName,
                ContentType = file.ContentType,
                Extension = ".pdf",
                FileSize = file.Length
            });
        }

        public Task<StoredFileDownloadDto> OpenReadAsync(
            string storageKey,
            CancellationToken cancellationToken = default)
        {
            OpenCount++;
            return Task.FromResult(new StoredFileDownloadDto
            {
                Content = new MemoryStream(new byte[] { 1, 2, 3 }),
                ContentType = "application/pdf",
                DownloadFileName = "document.pdf"
            });
        }

        public Task DeleteAsync(
            string storageKey,
            CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}
