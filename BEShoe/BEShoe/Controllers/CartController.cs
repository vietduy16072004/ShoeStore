using BEShoe.DTO;
using BEShoe.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

using BEShoe.Interfaces;

namespace BEShoe.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize] // BẮT BUỘC ĐĂNG NHẬP (Phải gửi kèm Bearer Token)
    public class CartController : ControllerBase
    {
        private readonly ICartService _cartService;

        public CartController(ICartService cartService)
        {
            _cartService = cartService;
        }

        // Lấy ID người dùng từ JWT Token
        private Guid GetUserId()
        {
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return Guid.Parse(userIdStr!);
        }

        [HttpGet]
        public async Task<IActionResult> GetMyCart()
        {
            var data = await _cartService.GetCartAsync(GetUserId());
            return Ok(new { success = true, data });
        }

        [HttpPost("add")]
        public async Task<IActionResult> AddToCart([FromBody] CartItemRequestDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var result = await _cartService.AddToCartAsync(GetUserId(), dto);
            if (!result.Success) return BadRequest(new { success = false, message = result.Message });

            return Ok(new { success = true, message = result.Message });
        }

        [HttpPut("update")]
        public async Task<IActionResult> UpdateCart([FromBody] CartItemUpdateDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var result = await _cartService.UpdateCartItemAsync(GetUserId(), dto);
            if (!result.Success) return BadRequest(new { success = false, message = result.Message });

            return Ok(new { success = true, message = result.Message });
        }

        [HttpDelete("{cartId}")]
        public async Task<IActionResult> RemoveFromCart(int cartId)
        {
            var result = await _cartService.RemoveFromCartAsync(GetUserId(), cartId);
            if (!result.Success) return BadRequest(new { success = false, message = result.Message });

            return Ok(new { success = true, message = result.Message });
        }

        [HttpPost("sync")]
        public async Task<IActionResult> SyncCart([FromBody] List<CartItemRequestDto> localCartItems)
        {
            if (localCartItems == null || !localCartItems.Any())
                return Ok(new { success = true, message = "Không có dữ liệu để đồng bộ." });

            var result = await _cartService.SyncLocalCartAsync(GetUserId(), localCartItems);
            return Ok(new { success = true, message = result.Message });
        }
    }
}
