using BEShoe.DTO;
using BEShoe.Enums;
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
    public class OrderController : ControllerBase
    {
        private readonly IOrderService _orderService;

        public OrderController(IOrderService orderService)
        {
            _orderService = orderService;
        }

        private Guid GetUserId()
        {
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return Guid.TryParse(userIdStr, out var guid) ? guid : Guid.Empty;
        }

        // ================= ADMIN ACTIONS =================

        [HttpGet("admin")]
        [Authorize]
        public async Task<IActionResult> GetAdminOrders([FromQuery] string? search, [FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate)
        {
            var data = await _orderService.GetAdminOrdersAsync(search, fromDate, toDate);
            return Ok(new { success = true, data });
        }

        [HttpGet("admin/{id}")]
        [Authorize]
        public async Task<IActionResult> GetAdminOrderDetail(long id)
        {
            var result = await _orderService.GetOrderDetailAsync(id);
            if (!result.Success) return NotFound(new { success = false, message = result.Message });
            return Ok(new { success = true, data = result.Data });
        }

        [HttpPost("admin/push-ghn/{id}")]
        [Authorize]
        public async Task<IActionResult> PushToGHN(long id)
        {
            var result = await _orderService.PushToGHNAsync(id);
            if (!result.Success) return BadRequest(new { success = false, message = result.Message });
            return Ok(new { success = true, message = result.Message });
        }

        [HttpPut("admin/status/{id}")]
        [Authorize]
        public async Task<IActionResult> UpdateStatus(long id, [FromBody] UpdateOrderStatusDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var result = await _orderService.UpdateStatusAsync(id, dto.NewStatus);
            if (!result.Success) return BadRequest(new { success = false, message = result.Message });
            return Ok(new { success = true, message = result.Message });
        }


        // ================= USER ACTIONS =================

        [HttpGet("history")]
        [Authorize]
        [SkipPermissionCheck]
        public async Task<IActionResult> GetUserHistory([FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate)
        {
            var data = await _orderService.GetUserOrdersHistoryAsync(GetUserId(), fromDate, toDate);
            return Ok(new { success = true, data });
        }

        [HttpGet("history/{id}")]
        [Authorize]
        [SkipPermissionCheck]
        public async Task<IActionResult> GetUserOrderDetail(long id)
        {
            var result = await _orderService.GetOrderDetailAsync(id, GetUserId());
            if (!result.Success) return NotFound(new { success = false, message = result.Message });
            return Ok(new { success = true, data = result.Data });
        }

        [HttpPost("cancel/{id}")]
        [Authorize]
        [SkipPermissionCheck]
        public async Task<IActionResult> CancelOrder(long id)
        {
            var result = await _orderService.CancelOrderAsync(id, GetUserId());
            if (!result.Success) return BadRequest(new { success = false, message = result.Message });
            return Ok(new { success = true, message = result.Message });
        }
    }
}
