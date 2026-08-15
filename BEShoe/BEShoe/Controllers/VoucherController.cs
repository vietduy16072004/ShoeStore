using BEShoe.Attributes;
using BEShoe.DTO;
using BEShoe.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace BEShoe.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [RequirePermission("MANAGE_DISCOUNT", "Quản lý Khuyến mãi")]
    public class VoucherController : ControllerBase
    {
        private readonly IVoucherService _voucherService;

        public VoucherController(IVoucherService voucherService)
        {
            _voucherService = voucherService;
        }

        private Guid? GetOptionalUserId()
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(value, out var userId) ? userId : null;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            return Ok(new { success = true, data = await _voucherService.GetAllAsync() });
        }

        [HttpGet("public")]
        [AllowAnonymous]
        public async Task<IActionResult> GetPublic([FromQuery] bool homeOnly = false)
        {
            return Ok(new { success = true, data = await _voucherService.GetPublicAsync(homeOnly) });
        }

        [HttpGet("available")]
        [AllowAnonymous]
        public async Task<IActionResult> GetAvailable()
        {
            return Ok(new { success = true, data = await _voucherService.GetAvailableAsync(GetOptionalUserId()) });
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _voucherService.GetByIdAsync(id);
            if (!result.Success) return NotFound(new { success = false, message = result.Message });
            return Ok(new { success = true, data = result.Data });
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] VoucherRequestDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var result = await _voucherService.CreateAsync(dto);
            if (!result.Success) return BadRequest(new { success = false, message = result.Message });
            return Ok(new { success = true, message = result.Message });
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] VoucherRequestDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var result = await _voucherService.UpdateAsync(id, dto);
            if (!result.Success) return BadRequest(new { success = false, message = result.Message });
            return Ok(new { success = true, message = result.Message });
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _voucherService.DeleteOrDeactivateAsync(id);
            if (!result.Success) return BadRequest(new { success = false, message = result.Message });
            return Ok(new { success = true, message = result.Message });
        }

        [HttpPost("distribute")]
        public async Task<IActionResult> Distribute([FromBody] VoucherDistributionRequestDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var result = await _voucherService.DistributeAsync(dto);
            return Ok(new { success = true, data = result, message = result.Message });
        }

        [HttpPost("validate")]
        [AllowAnonymous]
        public async Task<IActionResult> Validate([FromBody] VoucherValidationRequestDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var result = await _voucherService.ValidateAsync(GetOptionalUserId(), dto);
            if (!result.IsValid) return BadRequest(new { success = false, message = result.Message, data = result });
            return Ok(new { success = true, data = result });
        }
    }
}
