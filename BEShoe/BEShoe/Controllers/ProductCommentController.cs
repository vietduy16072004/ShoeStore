using BEShoe.DTO;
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
    [RequirePermission("MANAGE_CHAT", "Quản lý Chat và Bình luận")]
    public class ProductCommentController : ControllerBase
    {
        private readonly IProductCommentService _commentService;

        public ProductCommentController(IProductCommentService commentService)
        {
            _commentService = commentService;
        }

        private Guid GetUserId()
        {
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return Guid.TryParse(userIdStr, out var guid) ? guid : Guid.Empty;
        }

        // ================= PUBLIC =================
        [HttpGet("product/{productId}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetComments(int productId)
        {
            var data = await _commentService.GetCommentsByProductIdAsync(productId);
            return Ok(new { success = true, data });
        }

        // ================= USER =================
        [HttpPost]
        [Authorize]
        [SkipPermissionCheck]
        public async Task<IActionResult> AddComment([FromBody] CommentCreateRequestDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var userId = GetUserId();
            if (userId == Guid.Empty) return Unauthorized(new { success = false, message = "Bạn chưa đăng nhập." });

            var result = await _commentService.AddCommentAsync(userId, dto);
            if (!result.Success) return BadRequest(new { success = false, message = result.Message });

            return Ok(new { success = true, message = result.Message });
        }

        // ================= ADMIN =================

        [HttpGet("admin/unread-count")]
        [Authorize]
        public async Task<IActionResult> GetUnreadCount()
        {
            int count = await _commentService.GetUnreadCountAsync();
            return Ok(new { success = true, count = count });
        }

        [HttpGet("admin/unread-summary")]
        [Authorize]
        public async Task<IActionResult> GetUnreadSummary()
        {
            var data = await _commentService.GetUnreadSummaryAsync();
            return Ok(new { success = true, data });
        }

        [HttpPut("admin/mark-read/{id}")]
        [Authorize]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            var result = await _commentService.MarkAsReadAsync(id);
            return Ok(new { success = result.Success, message = result.Message });
        }

        [HttpPost("admin/reply")]
        [Authorize]
        public async Task<IActionResult> ReplyComment([FromBody] CommentReplyRequestDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var adminId = GetUserId();
            var result = await _commentService.ReplyCommentAsync(adminId, dto);
            if (!result.Success) return BadRequest(new { success = false, message = result.Message });

            return Ok(new { success = true, message = result.Message });
        }

        [HttpDelete("admin/{id}")]
        [Authorize]
        public async Task<IActionResult> DeleteComment(int id)
        {
            var result = await _commentService.DeleteCommentAsync(id);
            if (!result.Success) return BadRequest(new { success = false, message = result.Message });

            return Ok(new { success = true, message = result.Message });
        }
    }
}
