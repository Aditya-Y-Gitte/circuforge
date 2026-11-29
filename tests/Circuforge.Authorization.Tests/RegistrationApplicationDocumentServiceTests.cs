using System.Security.Cryptography;
using System.Text;
using backend.Data;
using backend.DTOs.Industry;
using backend.Modules.Registration.Contracts;
using backend.DTOs.Storage;
using backend.Models.Registration;
using backend.Modules.Registration.Services;
using backend.Services.Infrastructure;
using backend.Services.Storage;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using Xunit;

namespace Circuforge.Authorization.Tests;

public sealed class RegistrationApplicationDocumentServiceTests
{
    private const string TrackingSecret = "test-tracking-secret";

    [Fact]
    public async Task UploadCreatesApplicationDocumentWithoutCreatingIndustryDocument()
    {
        await using var context = CreateContext();
        var application = await AddApplicationAsync(context);
        var storage = new FakeFileStorageService();
        var service = CreateService(context, storage);

        var document = await service.UploadAsync(CreateUploadRequest(application));

        var stored = await context.RegistrationApplicationDocuments.SingleAsync();
        Assert.Equal(application.Id, stored.RegistrationApplicationId);
        Assert.Equal(RegistrationApplicationDocumentStatuses.PendingReview, document.Status);
        Assert.Empty(await context.IndustryDocuments.ToListAsync());
        Assert.Single(storage.StoredFiles);
    }

    [Fact]
    public async Task RejectedDocumentCanBeReplacedAndPreservesItsReviewRecord()
    {
        await using var context = CreateContext();
        var application = await AddApplicationAsync(context);
        var storage = new FakeFileStorageService();
        var service = CreateService(context, storage);
        var first = await service.UploadAsync(CreateUploadRequest(application));

        await service.ReviewAsync(
            application.Id,
            first.Id,
            new ReviewRegistrationApplicationDocumentDto
            {
                Status = RegistrationApplicationDocumentStatuses.Rejected,
                ApplicantVisibleRemarks = "The permit has expired."
            });
        var replacement = await service.ReplaceAsync(
            first.Id,
            CreateUploadRequest(application, "replacement.pdf"));

        var original = await context.RegistrationApplicationDocuments.SingleAsync(
            document => document.Id == first.Id);
        Assert.Equal(RegistrationApplicationDocumentStatuses.Replaced, original.Status);
        Assert.Equal("The permit has expired.", original.ApplicantVisibleRemarks);
        Assert.Equal(first.Id, replacement.ReplacesDocumentId);
        Assert.Equal(RegistrationApplicationDocumentStatuses.PendingReview, replacement.Status);
        Assert.Equal(2, storage.StoredFiles.Count);
    }

    [Fact]
    public async Task ApplicantDownloadRequiresTheCorrectTrackingSecret()
    {
        await using var context = CreateContext();
        var application = await AddApplicationAsync(context);
        var storage = new FakeFileStorageService();
        var service = CreateService(context, storage);
        var document = await service.UploadAsync(CreateUploadRequest(application));

        using var download = await service.OpenForApplicantAsync(
            document.Id,
            new RegistrationTrackingRequestDto
            {
                ApplicationReference = application.ApplicationReference,
                TrackingSecret = TrackingSecret
            });
        using var reader = new StreamReader(download.Content, Encoding.UTF8);
        Assert.Equal("permit content", await reader.ReadToEndAsync());

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            service.OpenForApplicantAsync(
                document.Id,
                new RegistrationTrackingRequestDto
                {
                    ApplicationReference = application.ApplicationReference,
                    TrackingSecret = "incorrect-secret"
                }));
    }

    [Fact]
    public async Task SpoofedPdfIsRejectedByStorageSignatureValidation()
    {
        var root = Path.Combine(
            Path.GetTempPath(),
            $"circuforge-file-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        try
        {
            var storage = new LocalFileStorageService(
                new FakeWebHostEnvironment(root),
                Options.Create(new FileStorageOptions()));
            var spoofed = new FormFile(
                new MemoryStream(Encoding.UTF8.GetBytes("not a pdf")),
                0,
                9,
                "File",
                "permit.pdf")
            {
                Headers = new HeaderDictionary(),
                ContentType = "application/pdf"
            };

            await Assert.ThrowsAsync<ArgumentException>(() =>
                storage.UploadAsync(
                    spoofed,
                    "registration-application-documents"));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task ValidPdfPassesStorageSignatureValidation()
    {
        var root = Path.Combine(
            Path.GetTempPath(),
            $"circuforge-file-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        try
        {
            var storage = new LocalFileStorageService(
                new FakeWebHostEnvironment(root),
                Options.Create(new FileStorageOptions()));
            var validBytes = Encoding.UTF8.GetBytes("%PDF-1.7\npermit");
            var valid = new FormFile(
                new MemoryStream(validBytes),
                0,
                validBytes.Length,
                "File",
                "permit.pdf")
            {
                Headers = new HeaderDictionary(),
                ContentType = "application/pdf"
            };

            var stored = await storage.UploadAsync(
                valid,
                "registration-application-documents");
            Assert.Equal(".pdf", stored.Extension);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task TerminalApplicationRejectsFurtherDocumentUpload()
    {
        await using var context = CreateContext();
        var application = await AddApplicationAsync(
            context,
            RegistrationApplicationStatuses.Approved);
        var service = CreateService(context, new FakeFileStorageService());

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.UploadAsync(CreateUploadRequest(application)));
    }

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;
        return new ApplicationDbContext(options);
    }

    private static async Task<RegistrationApplication> AddApplicationAsync(
        ApplicationDbContext context,
        string status = RegistrationApplicationStatuses.Submitted)
    {
        var application = new RegistrationApplication
        {
            Id = Guid.NewGuid(),
            ApplicationReference = $"REG-{Guid.NewGuid():N}",
            TrackingSecretHash = Convert.ToHexString(SHA256.HashData(
                Encoding.UTF8.GetBytes(TrackingSecret))),
            Status = status,
            CompanyName = "Document Test Company",
            GSTIN = "GSTIN-TEST",
            CIN = "CIN-TEST",
            Email = "documents@example.test",
            Phone = "1000000000",
            RegisteredAddress = "Document test address",
            SectorId = Guid.NewGuid(),
            PrimaryPlantName = "Document test plant",
            PrimaryPlantCode = "DOCUMENT-PLANT",
            PrimaryPlantType = "Mill",
            PrimaryPlantAddress = "Document plant address",
            PrimaryPlantAnnualCapacity = 1,
            PrimaryContactName = "Document Contact",
            PrimaryContactDesignation = "Manager",
            PrimaryContactEmail = "contact@example.test",
            PrimaryContactPhone = "1000000001",
            CreatedAt = DateTime.UtcNow
        };
        context.RegistrationApplications.Add(application);
        await context.SaveChangesAsync();
        return application;
    }

    private static UploadRegistrationApplicationDocumentDto CreateUploadRequest(
        RegistrationApplication application,
        string fileName = "permit.pdf") => new()
    {
        ApplicationReference = application.ApplicationReference,
        TrackingSecret = TrackingSecret,
        DocumentName = "Operating permit",
        DocumentType = "Permit",
        File = File(fileName)
    };

    private static IFormFile File(string fileName)
    {
        var bytes = Encoding.UTF8.GetBytes("permit content");
        return new FormFile(
            new MemoryStream(bytes),
            0,
            bytes.Length,
            "File",
            fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = "application/pdf"
        };
    }

    private sealed class FakeWebHostEnvironment : IWebHostEnvironment
    {
        public FakeWebHostEnvironment(string contentRootPath)
        {
            ContentRootPath = contentRootPath;
            WebRootPath = contentRootPath;
        }

        public string ApplicationName { get; set; } = "Circuforge.Tests";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; }
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public string ContentRootPath { get; set; }
        public string EnvironmentName { get; set; } = "Development";
    }

    private static RegistrationApplicationDocumentService CreateService(
        ApplicationDbContext context,
        FakeFileStorageService storage) =>
        new(
            context,
            storage,
            new FakeCurrentUserService(),
            new FakeClock());

    private sealed class FakeCurrentUserService : ICurrentUserService
    {
        public bool IsAuthenticated => true;
        public Guid UserId { get; } = Guid.NewGuid();
        public string Email => "officer@example.test";
        public string Role => "GOVERNMENT_OFFICER";
        public Guid? IndustryId => null;
    }

    private sealed class FakeClock : IDateTimeProvider
    {
        public DateTime UtcNow => new(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);
    }

    private sealed class FakeFileStorageService : IFileStorageService
    {
        public Dictionary<string, byte[]> StoredFiles { get; } = new();

        public async Task<StoredFileDto> UploadAsync(
            IFormFile file,
            string folder,
            CancellationToken cancellationToken = default)
        {
            await using var content = new MemoryStream();
            await file.CopyToAsync(content, cancellationToken);
            var key = $"{folder}/{Guid.NewGuid():N}{Path.GetExtension(file.FileName)}";
            StoredFiles.Add(key, content.ToArray());
            return new StoredFileDto
            {
                StorageKey = key,
                OriginalFileName = file.FileName,
                ContentType = file.ContentType,
                Extension = Path.GetExtension(file.FileName),
                FileSize = file.Length
            };
        }

        public Task<StoredFileDownloadDto> OpenReadAsync(
            string storageKey,
            CancellationToken cancellationToken = default)
        {
            var bytes = StoredFiles[storageKey];
            return Task.FromResult(new StoredFileDownloadDto
            {
                Content = new MemoryStream(bytes),
                ContentType = "application/pdf",
                DownloadFileName = "document.pdf"
            });
        }

        public Task DeleteAsync(
            string storageKey,
            CancellationToken cancellationToken = default)
        {
            StoredFiles.Remove(storageKey);
            return Task.CompletedTask;
        }
    }
}
