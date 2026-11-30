using backend.Data;
using backend.DTOs.WasteCertificates;
using backend.Models.Waste;
using backend.Services.Infrastructure;
using backend.Services.Storage;
using Microsoft.EntityFrameworkCore;

namespace backend.Services.Waste;

/// <summary>Provides industry-scoped waste certificate file operations.</summary>
public sealed class WasteCertificateService : IWasteCertificateService
{
    private readonly ApplicationDbContext _db;
    private readonly IFileStorageService _storage;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public WasteCertificateService(
        ApplicationDbContext db,
        IFileStorageService storage,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _storage = storage ?? throw new ArgumentNullException(nameof(storage));
        _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public async Task<WasteCertificateDto> UploadForCurrentIndustryAsync(
        Guid inventoryId,
        UploadWasteCertificateDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateRequest(inventoryId, request);
        var industryId = CurrentIndustryId();

        var inventoryExists = await _db.WasteInventories.AsNoTracking()
            .AnyAsync(x =>
                x.Id == inventoryId &&
                x.Plant.IndustryId == industryId &&
                !x.IsDeleted &&
                !x.Plant.IsDeleted,
                cancellationToken);
        if (!inventoryExists)
            throw new KeyNotFoundException(
                "Waste inventory was not found for the current industry.");

        var stored = await _storage.UploadAsync(
            request.File,
            "waste-certificates",
            cancellationToken);
        var now = _clock.UtcNow;
        var certificate = new WasteCertificate
        {
            Id = Guid.NewGuid(),
            WasteInventoryId = inventoryId,
            CertificateName = request.CertificateName.Trim(),
            CertificateNumber = request.CertificateNumber.Trim(),
            CertificateType = request.CertificateType.Trim(),
            LaboratoryName = request.LaboratoryName.Trim(),
            IssueDate = request.IssueDate,
            ExpiryDate = request.ExpiryDate,
            FileUrl = stored.StorageKey,
            FileType = stored.ContentType,
            Status = request.ExpiryDate is DateOnly expiry && expiry < DateOnly.FromDateTime(now)
                ? "Expired"
                : "Valid",
            IsBuyerVisible = request.IsBuyerVisible,
            Remarks = string.IsNullOrWhiteSpace(request.Remarks)
                ? null
                : request.Remarks.Trim(),
            CreatedAt = now,
            CreatedByUserId = _currentUser.UserId,
            IsDeleted = false
        };

        try
        {
            await _db.WasteCertificates.AddAsync(certificate, cancellationToken);
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await _storage.DeleteAsync(stored.StorageKey);
            throw;
        }

        return Map(certificate);
    }

    public async Task<StoredWasteCertificateDownloadDto> OpenVisibleAsync(
        Guid certificateId,
        CancellationToken cancellationToken = default)
    {
        if (certificateId == Guid.Empty)
            throw new ArgumentException(
                "Certificate identifier is required.",
                nameof(certificateId));
        var industryId = CurrentIndustryId();

        var certificate = await _db.WasteCertificates.AsNoTracking()
            .Where(x =>
                x.Id == certificateId &&
                !x.IsDeleted &&
                !x.WasteInventory.IsDeleted &&
                !x.WasteInventory.Plant.IsDeleted)
            .Select(x => new
            {
                x.CertificateName,
                x.FileUrl,
                OwnerIndustryId = x.WasteInventory.Plant.IndustryId,
                x.IsBuyerVisible,
                HasPublishedListing = x.WasteInventory.MarketplaceListings.Any(listing =>
                    !listing.IsDeleted &&
                    listing.IsPublished &&
                    listing.Status == "Published")
            })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new KeyNotFoundException("Certificate was not found.");

        if (certificate.OwnerIndustryId != industryId &&
            (!certificate.IsBuyerVisible || !certificate.HasPublishedListing))
        {
            throw new KeyNotFoundException(
                "Certificate was not found or is not visible.");
        }

        var file = await _storage.OpenReadAsync(
            certificate.FileUrl,
            cancellationToken);
        return new StoredWasteCertificateDownloadDto
        {
            Content = file.Content,
            ContentType = file.ContentType,
            DownloadFileName = SanitizeDownloadName(
                certificate.CertificateName,
                Path.GetExtension(certificate.FileUrl))
        };
    }

    private Guid CurrentIndustryId() =>
        _currentUser.IsAuthenticated &&
        _currentUser.IndustryId is Guid id &&
        id != Guid.Empty
            ? id
            : throw new UnauthorizedAccessException(
                "Current user is not associated with an industry.");

    private static void ValidateRequest(
        Guid inventoryId,
        UploadWasteCertificateDto request)
    {
        if (inventoryId == Guid.Empty)
            throw new ArgumentException(
                "Waste inventory identifier is required.",
                nameof(inventoryId));
        Require(request.CertificateName, nameof(request.CertificateName));
        Require(request.CertificateNumber, nameof(request.CertificateNumber));
        Require(request.CertificateType, nameof(request.CertificateType));
        Require(request.LaboratoryName, nameof(request.LaboratoryName));
        ArgumentNullException.ThrowIfNull(request.File);
        if (request.ExpiryDate.HasValue &&
            request.ExpiryDate.Value < request.IssueDate)
        {
            throw new ArgumentException(
                "Certificate expiry date cannot be earlier than its issue date.",
                nameof(request.ExpiryDate));
        }
    }

    private static void Require(string? value, string name)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException($"{name} is required.", name);
    }

    private static string SanitizeDownloadName(string name, string extension)
    {
        var safe = new string(name
            .Where(character =>
                !Path.GetInvalidFileNameChars().Contains(character) &&
                character is not '/' and not '\\')
            .ToArray())
            .Trim();
        return $"{(string.IsNullOrWhiteSpace(safe) ? "certificate" : safe)}{extension}";
    }

    private static WasteCertificateDto Map(WasteCertificate certificate) => new()
    {
        Id = certificate.Id,
        CertificateName = certificate.CertificateName,
        CertificateNumber = certificate.CertificateNumber,
        CertificateType = certificate.CertificateType,
        LaboratoryName = certificate.LaboratoryName,
        IssueDate = certificate.IssueDate,
        ExpiryDate = certificate.ExpiryDate,
        FileUrl = $"/api/v1/waste/certificates/{certificate.Id}/download",
        FileType = certificate.FileType,
        Status = certificate.Status,
        IsBuyerVisible = certificate.IsBuyerVisible,
        Remarks = certificate.Remarks
    };
}
