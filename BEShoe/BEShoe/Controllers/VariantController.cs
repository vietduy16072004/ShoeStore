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
    [RequirePermission("MANAGE_PRODUCT", "Quản lý Sản phẩm")]
    public class VariantController : ControllerBase
    {
        private readonly IVariantService _variantService;

        public VariantController(IVariantService variantService)
        {
            _variantService = variantService;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetAll()
        {
            var data = await _variantService.GetAllAsync();
            return Ok(new { success = true, data });
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] VariantDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var result = await _variantService.CreateAsync(dto);
            if (!result.Success) return BadRequest(new { success = false, message = result.Message });

            return Ok(new { success = true, message = result.Message, data = result.Data });
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] VariantDto dto)
        {
            if (id != dto.Variants_Id) return BadRequest(new { success = false, message = "ID không khớp." });
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var result = await _variantService.UpdateAsync(id, dto);
            if (!result.Success) return BadRequest(new { success = false, message = result.Message });

            return Ok(new { success = true, message = result.Message, data = result.Data });
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _variantService.DeleteAsync(id);
            if (!result.Success) return BadRequest(new { success = false, message = result.Message });

            return Ok(new { success = true, message = result.Message });
        }
    }
}
