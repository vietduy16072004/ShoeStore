using BEShoe.DTO;
using BEShoe.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Security.Claims;
using System.Threading.Tasks;

using BEShoe.Interfaces;
using BEShoe.Attributes;

namespace BEShoe.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [RequirePermission("MANAGE_CHAT", "Quản lý Chat và Bình luận")]
    public class ChatController : ControllerBase
    {
        private const string ManageChatPermission = "MANAGE_CHAT";

        private readonly IChatService _chatService;

        public ChatController(IChatService chatService)
        {
            _chatService = chatService;
        }

        // 1. API cho ADMIN: Lấy danh sách toàn bộ các phiên chat
        [HttpGet("sessions")]
        [Authorize]
        public async Task<IActionResult> GetSessions()
        {
            var sessions = await _chatService.GetAllSessionsAsync();
            return Ok(new { success = true, data = sessions });
        }

        [HttpGet("current-session")]
        [Authorize]
        [SkipPermissionCheck]
        public async Task<IActionResult> GetCurrentSession()
        {
            if (CanManageChat())
                return BadRequest(new { success = false, message = "Nhân viên hỗ trợ không sử dụng phiên chat khách hàng." });

            if (!TryGetCurrentUserId(out var userId))
                return Unauthorized(new { success = false, message = "Không xác định được người dùng." });

            var session = await _chatService.GetOrCreateUserSessionAsync(userId);
            return Ok(new { success = true, data = session });
        }

        [HttpPost("start-new-session")]
        [Authorize]
        [SkipPermissionCheck]
        public async Task<IActionResult> StartNewSession()
        {
            if (CanManageChat())
                return BadRequest(new { success = false, message = "Nhân viên hỗ trợ không sử dụng phiên chat khách hàng." });

            if (!TryGetCurrentUserId(out var userId))
                return Unauthorized(new { success = false, message = "Không xác định được người dùng." });

            var session = await _chatService.StartNewUserSessionAsync(userId);
            return Ok(new { success = true, data = session });
        }

        // 2. API cho KHÁCH & ADMIN: Lấy lịch sử tin nhắn của một phiên cụ thể
        [HttpGet("{sessionId}/messages")]
        [SkipPermissionCheck]
        public async Task<IActionResult> GetMessageHistory(Guid sessionId)
        {
            TryGetCurrentUserId(out var userId);
            var result = await _chatService.GetMessagesHistoryAsync(sessionId, userId, CanManageChat());

            if (!result.Success)
                return Forbid();

            return Ok(new { success = true, data = result.Messages });
        }

        private bool TryGetCurrentUserId(out Guid userId)
        {
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return Guid.TryParse(userIdStr, out userId);
        }

        private bool CanManageChat()
        {
            return User.IsInRole("Admin") || User.HasClaim("permission", ManageChatPermission);
        }
    }
}
