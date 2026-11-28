using System.Text.Json;
using backend.Data;
using backend.DTOs.Plants;
using backend.Models.Audit;
using backend.Services.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace backend.Services.Government;

public sealed class FacilityVerificationService : IFacilityVerificationService
{
    private readonly ApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public FacilityVerificationService(
        ApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public Task<PlantDto> VerifyAsync(
        Guid plantId,
        string? notes,
        CancellationToken cancellationToken = default) =>
        SetVerifiedAsync(plantId, isVerified: true, notes, cancellationToken);

    public Task<PlantDto> RejectAsync(
        Guid plantId,
        string? notes,
        CancellationToken cancellationToken = default) =>
        SetVerifiedAsync(plantId, isVerified: false, notes, cancellationToken);

    private async Task<PlantDto> SetVerifiedAsync(
        Guid plantId,
        bool isVerified,
        string? notes,
        CancellationToken cancellationToken)
    {
        if (plantId == Guid.Empty)
        {
            throw new ArgumentException("Plant identifier cannot be empty.", nameof(plantId));
        }

        var plant = await _db.Plants
            .Include(item => item.Industry)
            .FirstOrDefaultAsync(item =>
                item.Id == plantId && !item.IsDeleted,
                cancellationToken)
            ?? throw new KeyNotFoundException("Facility was not found.");

        if (!plant.Industry.Status.Equals(
                "Active",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "The facility's industry must be active before verification.");
        }

        var now = _clock.UtcNow;
        var userId = _currentUser.UserId;
        plant.IsVerified = isVerified;
        plant.VerifiedAt = isVerified ? now : null;
        plant.VerifiedByUserId = isVerified ? userId : null;
        plant.VerificationNotes = string.IsNullOrWhiteSpace(notes)
            ? null
            : notes.Trim();
        plant.UpdatedAt = now;
        plant.UpdatedByUserId = userId;

        _db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Module = "Registration",
            Action = isVerified ? "VerifyFacility" : "RejectFacilityVerification",
            EntityName = nameof(backend.Models.Industries.Plant),
            EntityId = plant.Id,
            Description = isVerified
                ? "Government verified the facility."
                : "Government rejected facility verification.",
            NewValuesJson = JsonSerializer.Serialize(new
            {
                plant.Id,
                plant.IsVerified,
                plant.VerifiedAt,
                plant.VerificationNotes
            }),
            EventTimestamp = now,
            CreatedAt = now
        });

        await _db.SaveChangesAsync(cancellationToken);
        return new PlantDto
        {
            Id = plant.Id,
            IndustryId = plant.IndustryId,
            Name = plant.Name,
            PlantCode = plant.PlantCode,
            PlantType = plant.PlantType,
            Address = plant.Address,
            Latitude = plant.Latitude,
            Longitude = plant.Longitude,
            AnnualCapacity = plant.AnnualCapacity,
            EmployeeCount = plant.EmployeeCount,
            IsPrimary = plant.IsPrimary,
            Status = plant.Status,
            IsVerified = plant.IsVerified,
            VerifiedAt = plant.VerifiedAt
        };
    }
}
