using BEShoe.Attributes;
using BEShoe.DTO;
using BEShoe.Enums;
using BEShoe.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace BEShoe.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    [RequirePermission("MANAGE_ORDER", "Quản lý Đơn hàng")]
    public class WarrantyController : ControllerBase
    {
        private readonly IWarrantyService _warrantyService;

        public WarrantyController(IWarrantyService warrantyService)
        {
            _warrantyService = warrantyService;
        }

        private Guid GetUserId()
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(value, out var userId) ? userId : Guid.Empty;
        }

        [HttpGet("admin/policy")]
        public async Task<IActionResult> GetPolicy()
        {
            return Ok(new { success = true, data = await _warrantyService.GetPolicyAsync() });
        }

        [HttpPut("admin/policy")]
        public async Task<IActionResult> UpdatePolicy([FromBody] UpdateWarrantyPolicyDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var result = await _warrantyService.UpdatePolicyAsync(dto);
            if (!result.Success) return BadRequest(new { success = false, message = result.Message });
            return Ok(new { success = true, message = result.Message, data = result.Data });
        }

        [HttpGet("eligibility/{orderId:long}")]
        [SkipPermissionCheck]
        public async Task<IActionResult> GetEligibility(long orderId)
        {
            var result = await _warrantyService.GetEligibilityAsync(orderId, GetUserId());
            if (!result.Success) return BadRequest(new { success = false, message = result.Message });
            return Ok(new { success = true, data = result.Data });
        }

        [HttpPost]
        [SkipPermissionCheck]
        [RequestSizeLimit(30 * 1024 * 1024)]
        public async Task<IActionResult> Create([FromForm] CreateWarrantyRequestDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var result = await _warrantyService.CreateAsync(dto, GetUserId());
            if (!result.Success) return BadRequest(new { success = false, message = result.Message });
            return Ok(new { success = true, message = result.Message, data = new { warrantyRequestId = result.RequestId } });
        }

        [HttpGet("my")]
        [SkipPermissionCheck]
        public async Task<IActionResult> GetMyRequests()
        {
            return Ok(new { success = true, data = await _warrantyService.GetUserRequestsAsync(GetUserId()) });
        }

        [HttpGet("my/{id:long}")]
        [SkipPermissionCheck]
        public async Task<IActionResult> GetMyDetail(long id)
        {
            var result = await _warrantyService.GetDetailAsync(id, GetUserId());
            if (!result.Success) return NotFound(new { success = false, message = result.Message });
            return Ok(new { success = true, data = result.Data });
        }

        [HttpPost("my/{id:long}/cancel")]
        [SkipPermissionCheck]
        public async Task<IActionResult> Cancel(long id)
        {
            var result = await _warrantyService.CancelAsync(id, GetUserId());
            if (!result.Success) return BadRequest(new { success = false, message = result.Message });
            return Ok(new { success = true, message = result.Message });
        }

        [HttpGet("admin")]
        public async Task<IActionResult> GetAdminRequests([FromQuery] WarrantyStatus? status)
        {
            return Ok(new { success = true, data = await _warrantyService.GetAdminRequestsAsync(status) });
        }

        [HttpGet("admin/{id:long}")]
        public async Task<IActionResult> GetAdminDetail(long id)
        {
            var result = await _warrantyService.GetDetailAsync(id);
            if (!result.Success) return NotFound(new { success = false, message = result.Message });
            return Ok(new { success = true, data = result.Data });
        }

        [HttpPut("admin/{id:long}/review")]
        public async Task<IActionResult> Review(long id, [FromBody] ReviewWarrantyRequestDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var result = await _warrantyService.ReviewAsync(id, dto);
            if (!result.Success) return BadRequest(new { success = false, message = result.Message });
            return Ok(new { success = true, message = result.Message });
        }

        [HttpPut("admin/{id:long}/status")]
        public async Task<IActionResult> UpdateStatus(long id, [FromBody] UpdateWarrantyStatusDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var result = await _warrantyService.UpdateStatusAsync(id, dto);
            if (!result.Success) return BadRequest(new { success = false, message = result.Message });
            return Ok(new { success = true, message = result.Message });
        }
    }
}
