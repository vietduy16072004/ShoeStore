using Microsoft.AspNetCore.Mvc;
using BEShoe.DTO;
using BEShoe.Services;

using BEShoe.Interfaces;
using BEShoe.Attributes;
using Microsoft.AspNetCore.Authorization;

namespace BEShoe.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [RequirePermission("MANAGE_PRODUCT", "Quản lý Sản phẩm")]
    public class ProductDetailController : ControllerBase
    {
        private readonly IProductDetailService _detailService;

        public ProductDetailController(IProductDetailService detailService)
        {
            _detailService = detailService;
        }

        [HttpGet("product/{productId}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetByProductId(int productId)
        {
            var data = await _detailService.GetByProductIdAsync(productId);
            return Ok(new { success = true, data });
        }

        [HttpGet("{id}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetDetailById(int id)
        {
            var data = await _detailService.GetDetailByIdAsync(id);
            if (data == null) return NotFound(new { success = false, message = "Không tìm thấy chi tiết sản phẩm" });
            return Ok(new { success = true, data });
        }

        [HttpPost]
        public async Task<IActionResult> CreateDetail([FromForm] ProductDetailRequestDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(new { success = false, message = "Dữ liệu không hợp lệ", errors = ModelState });

            var result = await _detailService.CreateDetailAsync(dto);
            if (!result.Success) return BadRequest(new { success = false, message = result.Message });
            return Ok(new { success = true, message = result.Message });
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateDetail(int id, [FromForm] ProductDetailRequestDto dto)
        {
            if (id != dto.ProductDetail_Id) return BadRequest(new { success = false, message = "ID không hợp lệ" });
            if (!ModelState.IsValid) return BadRequest(new { success = false, message = "Dữ liệu không hợp lệ", errors = ModelState });

            var result = await _detailService.UpdateDetailAsync(id, dto);
            if (!result.Success) return BadRequest(new { success = false, message = result.Message });
            return Ok(new { success = true, message = result.Message });
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteDetail(int id)
        {
            var result = await _detailService.DeleteDetailAsync(id);
            if (!result.Success) return BadRequest(new { success = false, message = result.Message });
            return Ok(new { success = true, message = result.Message });
        }

        [HttpDelete("image/{imageId}")]
        public async Task<IActionResult> DeleteImage(int imageId)
        {
            var result = await _detailService.DeleteImageAsync(imageId);
            if (!result.Success) return NotFound(new { success = false, message = result.Message });
            return Ok(new { success = true, message = result.Message });
        }

        [HttpPut("image/{imageId}")]
        public async Task<IActionResult> ReplaceImage(int imageId, [FromForm] IFormFile newFile)
        {
            var result = await _detailService.ReplaceImageAsync(imageId, newFile);
            if (!result.Success) return BadRequest(new { success = false, message = result.Message });
            return Ok(new { success = true, newUrl = result.NewUrl, message = result.Message });
        }
    }
}
