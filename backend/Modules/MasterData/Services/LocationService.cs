using backend.Data;
using backend.DTOs.Common;
using backend.DTOs.Masters.Locations;
using backend.Models.Masters;
using Microsoft.EntityFrameworkCore;

namespace backend.Services.Masters;

/// <summary>
/// Provides operations for managing locations.
/// </summary>
public class LocationService : ILocationService
{
    private readonly ApplicationDbContext _context;

    public LocationService(
        ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<LocationDto>> GetAllAsync()
    {
        return await _context.Locations
            .Where(x => !x.IsDeleted)
            .Select(x => new LocationDto
            {
                Id = x.Id,
                Country = x.Country,
                State = x.State,
                District = x.District,
                City = x.City,
                PostalCode = x.PostalCode,
                Latitude = x.Latitude,
                Longitude = x.Longitude
            })
            .ToListAsync();
    }

    public async Task<LocationDto?> GetByIdAsync(
        Guid id)
    {
        return await _context.Locations
            .Where(x =>
                x.Id == id &&
                !x.IsDeleted)
            .Select(x => new LocationDto
            {
                Id = x.Id,
                Country = x.Country,
                State = x.State,
                District = x.District,
                City = x.City,
                PostalCode = x.PostalCode,
                Latitude = x.Latitude,
                Longitude = x.Longitude
            })
            .FirstOrDefaultAsync();
    }

    public async Task<PaginationResponseDto<LocationDto>>
        GetPagedAsync(
            PaginationRequestDto request)
    {
        var query = _context.Locations
            .Where(x => !x.IsDeleted);

        if (!string.IsNullOrWhiteSpace(
            request.SearchTerm))
        {
            query = query.Where(x =>
                x.Country.Contains(request.SearchTerm) ||
                x.State.Contains(request.SearchTerm) ||
                x.City.Contains(request.SearchTerm));
        }

        var totalRecords =
            await query.CountAsync();

        var items = await query
            .Skip((request.PageNumber - 1)
                * request.PageSize)
            .Take(request.PageSize)
            .Select(x => new LocationDto
            {
                Id = x.Id,
                Country = x.Country,
                State = x.State,
                District = x.District,
                City = x.City,
                PostalCode = x.PostalCode,
                Latitude = x.Latitude,
                Longitude = x.Longitude
            })
            .ToListAsync();

        return new PaginationResponseDto<LocationDto>
        {
            Items = items,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalRecords = totalRecords,
            TotalPages = (int)Math.Ceiling(
                totalRecords /
                (double)request.PageSize)
        };
    }

    public async Task<LocationDto> CreateAsync(
        CreateLocationDto dto)
    {
        var location = new Location
        {
            Id = Guid.NewGuid(),
            Country = dto.Country,
            State = dto.State,
            District = dto.District,
            City = dto.City,
            PostalCode = dto.PostalCode,
            Latitude = dto.Latitude,
            Longitude = dto.Longitude,
            CreatedAt = DateTime.UtcNow
        };

        _context.Locations.Add(location);

        await _context.SaveChangesAsync();

        return new LocationDto
        {
            Id = location.Id,
            Country = location.Country,
            State = location.State,
            District = location.District,
            City = location.City,
            PostalCode = location.PostalCode,
            Latitude = location.Latitude,
            Longitude = location.Longitude
        };
    }

    public async Task<LocationDto> UpdateAsync(
        Guid id,
        UpdateLocationDto dto)
    {
        var location = await _context.Locations
            .FirstOrDefaultAsync(x =>
                x.Id == id &&
                !x.IsDeleted);

        if (location == null)
        {
            throw new Exception(
                "Location not found.");
        }

        location.Country = dto.Country;
        location.State = dto.State;
        location.District = dto.District;
        location.City = dto.City;
        location.PostalCode = dto.PostalCode;
        location.Latitude = dto.Latitude;
        location.Longitude = dto.Longitude;
        location.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return new LocationDto
        {
            Id = location.Id,
            Country = location.Country,
            State = location.State,
            District = location.District,
            City = location.City,
            PostalCode = location.PostalCode,
            Latitude = location.Latitude,
            Longitude = location.Longitude
        };
    }

    public async Task<bool> DeleteAsync(
        Guid id)
    {
        var location = await _context.Locations
            .FirstOrDefaultAsync(x =>
                x.Id == id &&
                !x.IsDeleted);

        if (location == null)
        {
            throw new Exception(
                "Location not found.");
        }

        location.IsDeleted = true;
        location.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return true;
    }
}
