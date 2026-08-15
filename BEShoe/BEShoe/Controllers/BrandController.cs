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
    public class BrandController : ControllerBase
    {
        private readonly IBrandService _brandService;
        public BrandController(IBrandService brandService) => _brandService = brandService;

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetAll() => Ok(new { success = true, data = await _brandService.GetAllAsync() });

        [HttpGet("{id}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetById(int id)
        {
            var data = await _brandService.GetByIdAsync(id);
            if (data == null) return NotFound(new { success = false, message = "Không tìm thấy thương hiệu!" });
            return Ok(new { success = true, data });
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] BrandDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var result = await _brandService.CreateAsync(dto);
            if (!result.Success) return BadRequest(new { success = false, message = result.Message });
            return Ok(new { success = true, message = result.Message, data = result.Data });
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] BrandDto dto)
        {
            if (id != dto.Brand_Id) return BadRequest(new { success = false, message = "ID không khớp." });
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var result = await _brandService.UpdateAsync(id, dto);
            if (!result.Success) return BadRequest(new { success = false, message = result.Message });
            return Ok(new { success = true, message = result.Message, data = result.Data });
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _brandService.DeleteAsync(id);
            if (!result.Success) return BadRequest(new { success = false, message = result.Message });
            return Ok(new { success = true, message = result.Message });
        }
    }
}
