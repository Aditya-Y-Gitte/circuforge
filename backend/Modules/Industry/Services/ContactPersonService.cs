using backend.Data;
using backend.DTOs.Common;
using backend.DTOs.ContactPersons;
using backend.Models.Industries;
using Microsoft.EntityFrameworkCore;

namespace backend.Services.Industries;

/// <summary>
/// Provides operations for creating, retrieving, updating,
/// and soft deleting industry and plant contact persons.
///
/// A contact person must belong to an active industry.
/// A contact may optionally be associated with a plant,
/// but that plant must belong to the same industry.
/// </summary>
public class ContactPersonService : IContactPersonService
{
    private readonly ApplicationDbContext _context;

    /// <summary>
    /// Initializes a new instance of the
    /// <see cref="ContactPersonService"/> class.
    /// </summary>
    /// <param name="context">
    /// Database context used to access Circuforge data.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when the database context is null.
    /// </exception>
    public ContactPersonService(
        ApplicationDbContext context)
    {
        _context = context
            ?? throw new ArgumentNullException(
                nameof(context));
    }

    /// <summary>
    /// Retrieves all active contact persons.
    ///
    /// Soft-deleted contact persons are excluded,
    /// and results are ordered by full name.
    /// </summary>
    /// <returns>
    /// A collection containing all active contact persons.
    /// </returns>
    public async Task<List<ContactPersonDto>>
        GetAllAsync()
    {
        return await _context.ContactPersons
            .AsNoTracking()
            .Where(x => !x.IsDeleted)
            .OrderBy(x => x.FullName)
            .Select(x => new ContactPersonDto
            {
                Id = x.Id,
                IndustryId = x.IndustryId,
                PlantId = x.PlantId,
                FullName = x.FullName,
                Designation = x.Designation,
                Email = x.Email,
                Phone = x.Phone,
                IsPrimary = x.IsPrimary
            })
            .ToListAsync();
    }

    /// <summary>
    /// Retrieves an active contact person by identifier.
    /// </summary>
    /// <param name="id">
    /// Unique identifier of the contact person.
    /// </param>
    /// <returns>
    /// The matching contact person, or null when no active
    /// contact person exists with the supplied identifier.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// Thrown when the identifier is empty.
    /// </exception>
    public async Task<ContactPersonDto?> GetByIdAsync(
        Guid id)
    {
        ValidateIdentifier(
            id,
            "Contact person");

        return await _context.ContactPersons
            .AsNoTracking()
            .Where(x =>
                x.Id == id &&
                !x.IsDeleted)
            .Select(x => new ContactPersonDto
            {
                Id = x.Id,
                IndustryId = x.IndustryId,
                PlantId = x.PlantId,
                FullName = x.FullName,
                Designation = x.Designation,
                Email = x.Email,
                Phone = x.Phone,
                IsPrimary = x.IsPrimary
            })
            .FirstOrDefaultAsync();
    }

    /// <summary>
    /// Retrieves active contact persons using pagination,
    /// search, and sorting.
    ///
    /// Search is applied to the contact person's full name,
    /// designation, email address, and phone number.
    /// </summary>
    /// <param name="request">
    /// Pagination, search, and sorting options.
    /// </param>
    /// <returns>
    /// A paginated collection of active contact persons.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when the pagination request is null.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the page number or page size is invalid.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Thrown when an unsupported sorting property is supplied.
    /// </exception>
    public async Task<
        PaginationResponseDto<ContactPersonDto>>
        GetPagedAsync(
            PaginationRequestDto request)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidatePagination(request);

        var query = _context.ContactPersons
            .AsNoTracking()
            .Where(x => !x.IsDeleted);

        var searchTerm =
            request.SearchTerm?.Trim();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var searchPattern =
                $"%{searchTerm}%";

            query = query.Where(x =>
                EF.Functions.ILike(
                    x.FullName,
                    searchPattern) ||
                EF.Functions.ILike(
                    x.Designation,
                    searchPattern) ||
                EF.Functions.ILike(
                    x.Email,
                    searchPattern) ||
                EF.Functions.ILike(
                    x.Phone,
                    searchPattern));
        }

        var totalRecords =
            await query.CountAsync();

        query = ApplySorting(
            query,
            request.SortBy,
            request.SortDescending);

        var items = await query
            .Skip(
                (request.PageNumber - 1) *
                request.PageSize)
            .Take(request.PageSize)
            .Select(x => new ContactPersonDto
            {
                Id = x.Id,
                IndustryId = x.IndustryId,
                PlantId = x.PlantId,
                FullName = x.FullName,
                Designation = x.Designation,
                Email = x.Email,
                Phone = x.Phone,
                IsPrimary = x.IsPrimary
            })
            .ToListAsync();

        return new PaginationResponseDto<ContactPersonDto>
        {
            Items = items,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalRecords = totalRecords,
            TotalPages = totalRecords == 0
                ? 0
                : (int)Math.Ceiling(
                    totalRecords /
                    (double)request.PageSize)
        };
    }

    /// <summary>
    /// Creates a new contact person for an industry.
    ///
    /// When a plant identifier is provided, the service
    /// verifies that the plant belongs to the specified industry.
    ///
    /// If the new contact is marked as primary, the service
    /// removes primary status from the industry's existing
    /// primary contact persons.
    /// </summary>
    /// <param name="dto">
    /// Information required to create the contact person.
    /// </param>
    /// <returns>
    /// The newly created contact person.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when the DTO is null.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Thrown when required values are missing or invalid.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the industry or plant is invalid, or when
    /// the same active email is already registered for
    /// the industry.
    /// </exception>
    public async Task<ContactPersonDto> CreateAsync(
        CreateContactPersonDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        ValidateCreateDto(dto);

        await ValidateIndustryAsync(
            dto.IndustryId);

        await ValidatePlantAsync(
            dto.PlantId,
            dto.IndustryId);

        var normalizedEmail =
            dto.Email.Trim();

        var duplicateEmail =
            await _context.ContactPersons
                .AsNoTracking()
                .AnyAsync(x =>
                    x.IndustryId ==
                    dto.IndustryId &&
                    !x.IsDeleted &&
                    x.Email ==
                    normalizedEmail);

        if (duplicateEmail)
        {
            throw new InvalidOperationException(
                "An active contact person with this email " +
                "already exists for the industry.");
        }

        var contact = new ContactPerson
        {
            Id = Guid.NewGuid(),
            IndustryId = dto.IndustryId,
            PlantId = dto.PlantId,
            FullName = dto.FullName.Trim(),
            Designation =
                dto.Designation.Trim(),
            Email = normalizedEmail,
            Phone = dto.Phone.Trim(),
            IsPrimary = dto.IsPrimary,
            CreatedAt = DateTime.UtcNow,
            IsDeleted = false
        };

        await using var transaction =
            await _context.Database
                .BeginTransactionAsync();

        try
        {
            if (contact.IsPrimary)
            {
                await RemoveExistingPrimaryContactsAsync(
                    contact.IndustryId,
                    excludedContactId: null);
            }

            await _context.ContactPersons
                .AddAsync(contact);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateException exception)
        {
            await transaction.RollbackAsync();

            throw new InvalidOperationException(
                "The contact person could not be created. " +
                "Verify that the industry, plant, and contact " +
                "information are valid.",
                exception);
        }

        return MapToDto(contact);
    }

    /// <summary>
    /// Updates an existing active contact person.
    ///
    /// The contact remains associated with its original
    /// industry because the update DTO does not expose
    /// an industry identifier.
    ///
    /// When a plant identifier is supplied, the plant must
    /// belong to the contact person's industry.
    /// </summary>
    /// <param name="id">
    /// Unique identifier of the contact person.
    /// </param>
    /// <param name="dto">
    /// Updated contact person information.
    /// </param>
    /// <returns>
    /// The updated contact person.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when the DTO is null.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Thrown when the identifier or DTO values are invalid.
    /// </exception>
    /// <exception cref="KeyNotFoundException">
    /// Thrown when the contact person does not exist.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the plant is invalid or another active
    /// contact uses the same email for the industry.
    /// </exception>
    public async Task<ContactPersonDto> UpdateAsync(
        Guid id,
        UpdateContactPersonDto dto)
    {
        ValidateIdentifier(
            id,
            "Contact person");

        ArgumentNullException.ThrowIfNull(dto);

        ValidateUpdateDto(dto);

        var contact =
            await _context.ContactPersons
                .FirstOrDefaultAsync(x =>
                    x.Id == id &&
                    !x.IsDeleted);

        if (contact is null)
        {
            throw new KeyNotFoundException(
                $"Contact person with ID '{id}' was not found.");
        }

        await ValidatePlantAsync(
            dto.PlantId,
            contact.IndustryId);

        var normalizedEmail =
            dto.Email.Trim();

        var duplicateEmail =
            await _context.ContactPersons
                .AsNoTracking()
                .AnyAsync(x =>
                    x.Id != id &&
                    x.IndustryId ==
                    contact.IndustryId &&
                    !x.IsDeleted &&
                    x.Email ==
                    normalizedEmail);

        if (duplicateEmail)
        {
            throw new InvalidOperationException(
                "Another active contact person with this email " +
                "already exists for the industry.");
        }

        await using var transaction =
            await _context.Database
                .BeginTransactionAsync();

        try
        {
            if (dto.IsPrimary)
            {
                await RemoveExistingPrimaryContactsAsync(
                    contact.IndustryId,
                    contact.Id);
            }

            contact.PlantId = dto.PlantId;
            contact.FullName =
                dto.FullName.Trim();
            contact.Designation =
                dto.Designation.Trim();
            contact.Email = normalizedEmail;
            contact.Phone = dto.Phone.Trim();
            contact.IsPrimary =
                dto.IsPrimary;
            contact.UpdatedAt =
                DateTime.UtcNow;

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateConcurrencyException exception)
        {
            await transaction.RollbackAsync();

            throw new InvalidOperationException(
                "The contact person was modified by another " +
                "operation. Reload the record and try again.",
                exception);
        }
        catch (DbUpdateException exception)
        {
            await transaction.RollbackAsync();

            throw new InvalidOperationException(
                "The contact person could not be updated. " +
                "Verify that the plant and contact information " +
                "are valid.",
                exception);
        }

        return MapToDto(contact);
    }

    /// <summary>
    /// Soft deletes an active contact person.
    ///
    /// The contact person remains in the database but is
    /// excluded from normal service queries.
    /// </summary>
    /// <param name="id">
    /// Unique identifier of the contact person.
    /// </param>
    /// <returns>
    /// True after the contact person has been soft deleted.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// Thrown when the identifier is empty.
    /// </exception>
    /// <exception cref="KeyNotFoundException">
    /// Thrown when the contact person does not exist.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the update cannot be saved.
    /// </exception>
    public async Task<bool> DeleteAsync(
        Guid id)
    {
        ValidateIdentifier(
            id,
            "Contact person");

        var contact =
            await _context.ContactPersons
                .FirstOrDefaultAsync(x =>
                    x.Id == id &&
                    !x.IsDeleted);

        if (contact is null)
        {
            throw new KeyNotFoundException(
                $"Contact person with ID '{id}' was not found.");
        }

        contact.IsDeleted = true;
        contact.IsPrimary = false;
        contact.UpdatedAt = DateTime.UtcNow;

        try
        {
            await _context.SaveChangesAsync();

            return true;
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new InvalidOperationException(
                "The contact person was modified by another " +
                "operation. Reload the record and try again.",
                exception);
        }
        catch (DbUpdateException exception)
        {
            throw new InvalidOperationException(
                "The contact person could not be deleted.",
                exception);
        }
    }

    /// <summary>
    /// Verifies that an active industry exists.
    /// </summary>
    private async Task ValidateIndustryAsync(
        Guid industryId)
    {
        ValidateIdentifier(
            industryId,
            "Industry");

        var industryExists =
            await _context.Industries
                .AsNoTracking()
                .AnyAsync(x =>
                    x.Id == industryId &&
                    !x.IsDeleted);

        if (!industryExists)
        {
            throw new InvalidOperationException(
                "The selected industry does not exist or is inactive.");
        }
    }

    /// <summary>
    /// Verifies that the optional plant exists and belongs
    /// to the specified industry.
    /// </summary>
    private async Task ValidatePlantAsync(
        Guid? plantId,
        Guid industryId)
    {
        if (!plantId.HasValue)
        {
            return;
        }

        ValidateIdentifier(
            plantId.Value,
            "Plant");

        var plant = await _context.Plants
            .AsNoTracking()
            .Where(x =>
                x.Id == plantId.Value &&
                !x.IsDeleted)
            .Select(x => new
            {
                x.IndustryId
            })
            .FirstOrDefaultAsync();

        if (plant is null)
        {
            throw new InvalidOperationException(
                "The selected plant does not exist or is inactive.");
        }

        if (plant.IndustryId != industryId)
        {
            throw new InvalidOperationException(
                "The selected plant does not belong to " +
                "the contact person's industry.");
        }
    }

    /// <summary>
    /// Removes primary status from other active contacts
    /// belonging to the same industry.
    /// </summary>
    private async Task RemoveExistingPrimaryContactsAsync(
        Guid industryId,
        Guid? excludedContactId)
    {
        var existingPrimaryContacts =
            await _context.ContactPersons
                .Where(x =>
                    x.IndustryId ==
                    industryId &&
                    !x.IsDeleted &&
                    x.IsPrimary &&
                    (!excludedContactId.HasValue ||
                     x.Id != excludedContactId.Value))
                .ToListAsync();

        var currentTime = DateTime.UtcNow;

        foreach (var existingContact
                 in existingPrimaryContacts)
        {
            existingContact.IsPrimary = false;
            existingContact.UpdatedAt =
                currentTime;
        }
    }

    /// <summary>
    /// Applies supported sorting to a contact-person query.
    /// </summary>
    private static IQueryable<ContactPerson>
        ApplySorting(
            IQueryable<ContactPerson> query,
            string? sortBy,
            bool descending)
    {
        var normalizedSortBy =
            sortBy?.Trim().ToLowerInvariant();

        return normalizedSortBy switch
        {
            null or "" => descending
                ? query.OrderByDescending(
                    x => x.CreatedAt)
                : query.OrderBy(
                    x => x.FullName),

            "fullname" => descending
                ? query.OrderByDescending(
                    x => x.FullName)
                : query.OrderBy(
                    x => x.FullName),

            "designation" => descending
                ? query.OrderByDescending(
                    x => x.Designation)
                : query.OrderBy(
                    x => x.Designation),

            "email" => descending
                ? query.OrderByDescending(
                    x => x.Email)
                : query.OrderBy(
                    x => x.Email),

            "isprimary" => descending
                ? query.OrderByDescending(
                    x => x.IsPrimary)
                : query.OrderBy(
                    x => x.IsPrimary),

            "createdat" => descending
                ? query.OrderByDescending(
                    x => x.CreatedAt)
                : query.OrderBy(
                    x => x.CreatedAt),

            _ => throw new ArgumentException(
                $"Unsupported contact-person sort property " +
                $"'{sortBy}'.",
                nameof(sortBy))
        };
    }

    /// <summary>
    /// Validates information used to create a contact person.
    /// </summary>
    private static void ValidateCreateDto(
        CreateContactPersonDto dto)
    {
        ValidateIdentifier(
            dto.IndustryId,
            "Industry");

        RequireText(
            dto.FullName,
            nameof(dto.FullName));

        RequireText(
            dto.Designation,
            nameof(dto.Designation));

        RequireText(
            dto.Email,
            nameof(dto.Email));

        RequireText(
            dto.Phone,
            nameof(dto.Phone));
    }

    /// <summary>
    /// Validates information used to update a contact person.
    /// </summary>
    private static void ValidateUpdateDto(
        UpdateContactPersonDto dto)
    {
        RequireText(
            dto.FullName,
            nameof(dto.FullName));

        RequireText(
            dto.Designation,
            nameof(dto.Designation));

        RequireText(
            dto.Email,
            nameof(dto.Email));

        RequireText(
            dto.Phone,
            nameof(dto.Phone));
    }

    /// <summary>
    /// Validates pagination values.
    /// </summary>
    private static void ValidatePagination(
        PaginationRequestDto request)
    {
        if (request.PageNumber < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request.PageNumber),
                "Page number must be at least 1.");
        }

        if (request.PageSize < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request.PageSize),
                "Page size must be at least 1.");
        }
    }

    /// <summary>
    /// Validates a required entity identifier.
    /// </summary>
    private static void ValidateIdentifier(
        Guid id,
        string entityName)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException(
                $"{entityName} identifier cannot be empty.",
                nameof(id));
        }
    }

    /// <summary>
    /// Validates a required text value.
    /// </summary>
    private static void RequireText(
        string? value,
        string propertyName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException(
                $"{propertyName} is required.",
                propertyName);
        }
    }

    /// <summary>
    /// Maps a contact-person entity to its DTO.
    /// </summary>
    private static ContactPersonDto MapToDto(
        ContactPerson contact)
    {
        return new ContactPersonDto
        {
            Id = contact.Id,
            IndustryId = contact.IndustryId,
            PlantId = contact.PlantId,
            FullName = contact.FullName,
            Designation = contact.Designation,
            Email = contact.Email,
            Phone = contact.Phone,
            IsPrimary = contact.IsPrimary
        };
    }
}
