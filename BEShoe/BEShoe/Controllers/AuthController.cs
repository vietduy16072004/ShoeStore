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
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequestDto dto)
        {
            var result = await _authService.LoginAsync(dto);
            if (!result.Success)
                return Unauthorized(new { success = false, message = result.Message });

            return Ok(new
            {
                success = true,
                message = result.Message,
                token = result.Token,
                role = result.Role,
                username = result.Username,
                userId = result.UserId,
                fullname = result.Fullname,
                mustChangePassword = result.MustChangePassword
            });
        }

        [HttpGet("google-config")]
        public IActionResult GetGoogleConfig([FromServices] IConfiguration configuration)
        {
            var clientId = configuration["Authentication:Google:ClientId"];
            if (string.IsNullOrWhiteSpace(clientId))
                return NotFound(new { success = false, message = "Chưa cấu hình Google Client ID." });

            return Ok(new { success = true, data = new { clientId } });
        }

        [HttpPost("login-google")]
        public async Task<IActionResult> LoginGoogle([FromBody] GoogleLoginRequestDto dto)
        {
            var result = await _authService.LoginWithGoogleAsync(dto);
            if (!result.Success)
                return Unauthorized(new { success = false, message = result.Message });

            return Ok(new
            {
                success = true,
                message = result.Message,
                token = result.Token,
                role = result.Role,
                username = result.Username,
                userId = result.UserId,
                fullname = result.Fullname,
                mustChangePassword = result.MustChangePassword
            });
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequestDto dto)
        {
            var result = await _authService.RegisterAsync(dto);
            if (!result.Success)
                return BadRequest(new { success = false, message = result.Message });

            return Ok(new { success = true, message = result.Message });
        }

        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDto dto)
        {
            var result = await _authService.ForgotPasswordAsync(dto);
            if (!result.Success)
                return BadRequest(new { success = false, message = result.Message });

            return Ok(new { success = true, message = result.Message });
        }

        [HttpGet("profile")]
        [Authorize]
        public async Task<IActionResult> GetProfile()
        {
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdStr) || !Guid.TryParse(userIdStr, out var userId))
                return Unauthorized();

            var profile = await _authService.GetProfileAsync(userId);
            if (profile == null)
                return NotFound(new { success = false, message = "Không tìm thấy thông tin người dùng" });

            return Ok(new { success = true, data = profile });
        }

        [HttpPut("profile")]
        [Authorize]
        public async Task<IActionResult> EditProfile([FromBody] UpdateProfileDto dto)
        {
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdStr) || !Guid.TryParse(userIdStr, out var userId))
                return Unauthorized();

            var result = await _authService.EditProfileAsync(userId, dto);
            if (!result.Success)
                return BadRequest(new { success = false, message = result.Message });

            return Ok(new { success = true, message = result.Message });
        }

        [HttpPut("change-password")]
        [Authorize]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
        {
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdStr) || !Guid.TryParse(userIdStr, out var userId))
                return Unauthorized();

            var result = await _authService.ChangePasswordAsync(userId, dto);
            if (!result.Success)
                return BadRequest(new { success = false, message = result.Message });

            return Ok(new { success = true, message = result.Message });
        }

        [HttpPost("logout")]
        public IActionResult Logout()
        {
            return Ok(new { success = true, message = "Đã đăng xuất. Vui lòng xóa Token ở Client." });
        }
    }
}
