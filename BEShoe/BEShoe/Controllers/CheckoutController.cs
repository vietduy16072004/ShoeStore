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
    public class CheckoutController : ControllerBase
    {
        private readonly ICheckoutService _checkoutService;

        public CheckoutController(ICheckoutService checkoutService)
        {
            _checkoutService = checkoutService;
        }

        private Guid GetUserId()
        {
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return Guid.TryParse(userIdStr, out var guid) ? guid : Guid.Empty;
        }

        private Guid? GetOptionalUserId()
        {
            var userId = GetUserId();
            return userId == Guid.Empty ? null : userId;
        }

        [HttpPost("place-order")]
        [Authorize]
        public async Task<IActionResult> PlaceOrder([FromBody] CheckoutRequestDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var userId = GetUserId();
            if (userId == Guid.Empty) return Unauthorized(new { success = false, message = "Bạn chưa đăng nhập." });

            var result = await _checkoutService.ProcessCheckoutAsync(userId, dto);

            if (!result.Success) return BadRequest(new { success = false, message = result.Message });

            // Nếu thanh toán VNPAY, React sẽ lấy data.paymentUrl này để window.location.href qua VNPAY
            return Ok(new { success = true, data = result });
        }

        [HttpPost("buy-now")]
        [AllowAnonymous]
        public async Task<IActionResult> BuyNow([FromBody] BuyNowCheckoutRequestDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var result = await _checkoutService.ProcessBuyNowAsync(GetOptionalUserId(), dto);
            if (!result.Success) return BadRequest(new { success = false, message = result.Message });

            return Ok(new { success = true, data = result });
        }

        // API Callback mà VNPAY sẽ tự động gọi (GET) sau khi thanh toán xong
        // (URL này tương ứng với CallbackUrl khai báo trong appsettings.json)
        [HttpGet("vnpay-return")]
        public async Task<IActionResult> VnpayReturn()
        {
            var result = await _checkoutService.ProcessVnpayReturnAsync(Request);
            var message = Uri.EscapeDataString(result.Message);

            if (result.ReturnToCheckout)
            {
                var checkoutMode = result.CheckoutMode == "buy-now" ? "&mode=buy-now" : string.Empty;
                return Redirect($"http://localhost:5173/checkout?vnpay=cancelled&message={message}{checkoutMode}");
            }

            var status = result.Success ? "success" : "failed";
            var orderId = result.OrderId.HasValue ? $"&orderId={result.OrderId.Value}" : string.Empty;

            return Redirect($"http://localhost:5173/checkout-success?status={status}&message={message}{orderId}");
        }
    }
}
