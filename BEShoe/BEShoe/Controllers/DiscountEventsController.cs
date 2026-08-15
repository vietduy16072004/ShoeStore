using BEShoe.DTO;
using BEShoe.Services;
using Microsoft.AspNetCore.Mvc;

using BEShoe.Interfaces;
using BEShoe.Attributes;
using Microsoft.AspNetCore.Authorization;

namespace BEShoe.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [RequirePermission("MANAGE_DISCOUNT", "Quản lý Khuyến mãi")]
    public class DiscountEventsController : ControllerBase
    {
        private readonly IDiscountEventService _discountEventService;

        public DiscountEventsController(IDiscountEventService discountEventService)
        {
            _discountEventService = discountEventService;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetAll()
        {
            var data = await _discountEventService.GetAllAsync();
            return Ok(new { success = true, data });
        }

        [HttpGet("{id}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _discountEventService.GetByIdAsync(id);
            if (!result.Success) return NotFound(new { success = false, message = result.Message });

            return Ok(new { success = true, data = result.Data });
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] DiscountEventRequestDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var result = await _discountEventService.CreateAsync(dto);
            if (!result.Success) return BadRequest(new { success = false, message = result.Message });

            return Ok(new { success = true, message = result.Message });
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] DiscountEventRequestDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var result = await _discountEventService.UpdateAsync(id, dto);
            if (!result.Success) return BadRequest(new { success = false, message = result.Message });

            return Ok(new { success = true, message = result.Message });
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _discountEventService.DeleteAsync(id);
            if (!result.Success) return BadRequest(new { success = false, message = result.Message });

            return Ok(new { success = true, message = result.Message });
        }
    }
}
