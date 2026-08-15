using BEShoe.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

using BEShoe.Interfaces;
using BEShoe.Attributes;

namespace BEShoe.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [RequirePermission("MANAGE_ORDER", "Quản lý Đơn hàng")]
    public class ShipmentController : ControllerBase
    {
        private readonly IShipmentService _shipmentService;

        public ShipmentController(IShipmentService shipmentService)
        {
            _shipmentService = shipmentService;
        }

        private Guid GetUserId()
        {
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(userIdValue, out var userId) ? userId : Guid.Empty;
        }

        [HttpGet("admin")]
        [Authorize]
        public async Task<IActionResult> GetAllShipments()
        {
            var data = await _shipmentService.GetAllShipmentsAsync();
            return Ok(new { success = true, data });
        }

        [HttpGet("tracking/{id}")]
        [Authorize]
        public async Task<IActionResult> GetTracking(long id)
        {
            var result = await _shipmentService.GetShipmentTrackingAsync(id);
            if (!result.Success) return NotFound(new { success = false, message = result.Message });

            return Ok(new { success = true, data = result.Data });
        }

        [HttpGet("tracking/{id}/mine")]
        [Authorize]
        [SkipPermissionCheck]
        public async Task<IActionResult> GetUserTracking(long id)
        {
            var userId = GetUserId();
            if (userId == Guid.Empty)
                return Unauthorized(new { success = false, message = "Thông tin xác thực người dùng không hợp lệ." });

            var result = await _shipmentService.GetUserShipmentTrackingAsync(id, userId);
            if (!result.Success) return NotFound(new { success = false, message = result.Message });

            return Ok(new { success = true, data = result.Data });
        }
    }
}
