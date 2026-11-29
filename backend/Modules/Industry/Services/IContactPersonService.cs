using backend.DTOs.Common;
using backend.DTOs.ContactPersons;

namespace backend.Services.Industries;

public interface IContactPersonService
{
    Task<ContactPersonDto> CreateAsync(
        CreateContactPersonDto dto);

    Task<ContactPersonDto?> GetByIdAsync(Guid id);

    Task<List<ContactPersonDto>> GetAllAsync();

    Task<PaginationResponseDto<ContactPersonDto>> GetPagedAsync(
        PaginationRequestDto request);

    Task<ContactPersonDto> UpdateAsync(
        Guid id,
        UpdateContactPersonDto dto);

    Task<bool> DeleteAsync(Guid id);
}
