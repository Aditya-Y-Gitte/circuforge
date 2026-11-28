using backend.DTOs.Common;
using backend.DTOs.WasteInventory;
using backend.Services.Waste;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace backend.Controllers; [ApiController][Authorize][Route("api/waste/inventory")] public class WasteInventoryController : ControllerBase { private readonly IWasteInventoryService _s; public WasteInventoryController(IWasteInventoryService s) => _s = s; [HttpGet] public async Task<ActionResult<PaginationResponseDto<WasteInventoryDto>>> Get([FromQuery] WasteInventorySearchDto q) => Ok(await _s.GetCurrentIndustryInventoryAsync(q)); }