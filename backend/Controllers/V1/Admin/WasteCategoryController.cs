using backend.DTOs.Admin.WasteCategory;
using backend.Services.Admin;
using backend.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers.V1.Admin;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.GovernmentSuperAdmin)]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/admin/waste-categories")]
public class WasteCategoryController
    : ControllerBase
{
    private readonly
        IWasteCategoryService _service;

    public WasteCategoryController(
        IWasteCategoryService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult>
        GetAll()
    {
        return Ok(
            await _service.GetAllAsync());
    }

    [HttpPost]
    public async Task<IActionResult>
        Create(
            CreateWasteCategoryRequest request)
    {
        return Ok(
            await _service.CreateAsync(
                request));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult>
        Update(
            Guid id,
            UpdateWasteCategoryRequest request)
    {
        await _service.UpdateAsync(
            id,
            request);

        return Ok(
            "Waste Category updated successfully");
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult>
        Delete(Guid id)
    {
        await _service.DeleteAsync(id);

        return Ok(
            "Waste Category deleted successfully");
    }
}
