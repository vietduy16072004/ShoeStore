using Microsoft.AspNetCore.Mvc;
using BEShoe.Enums;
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
    public class ProductController : ControllerBase
    {
        private readonly IProductService _productService;

        public ProductController(IProductService productService)
        {
            _productService = productService;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetAll(
            [FromQuery] string? searchName, [FromQuery] int? brandId,
            [FromQuery] int? categoryId, [FromQuery] StatusProduct? status, [FromQuery] int page = 1)
        {
            var (Items, TotalPages, CurrentPage, TotalCount) = await _productService.GetAllAsync(searchName, brandId, categoryId, status, page);
            return Ok(new { success = true, data = new { Items, TotalPages, CurrentPage, TotalCount } });
        }

        [HttpGet("{id}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetDetail(int id)
        {
            var data = await _productService.GetDetailAsync(id);
            if (data == null) return NotFound(new { success = false, message = "Không tìm thấy sản phẩm" });
            return Ok(new { success = true, data });
        }

        [HttpPost]
        public async Task<IActionResult> CreateProduct([FromForm] ProductRequestDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(new { success = false, message = "Dữ liệu không hợp lệ", errors = ModelState });

            var result = await _productService.CreateProductAsync(dto);
            if (!result.Success) return BadRequest(new { success = false, message = result.Message });

            return Ok(new { success = true, message = result.Message, data = result.ProductId });
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateProduct(int id, [FromForm] ProductRequestDto dto)
        {
            if (id != dto.Product_Id) return BadRequest(new { success = false, message = "ID không khớp" });
            if (!ModelState.IsValid) return BadRequest(new { success = false, message = "Dữ liệu không hợp lệ", errors = ModelState });

            var result = await _productService.UpdateProductAsync(id, dto);
            if (!result.Success) return BadRequest(new { success = false, message = result.Message });

            return Ok(new { success = true, message = result.Message });
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            var result = await _productService.DeleteProductAsync(id);
            if (!result.Success) return BadRequest(new { success = false, message = result.Message });
            return Ok(new { success = true, message = result.Message });
        }

        [HttpGet("search")]
        [AllowAnonymous]
        public async Task<IActionResult> Search([FromQuery] string term)
        {
            var results = await _productService.SearchAsync(term);
            return Ok(new { success = true, data = results });
        }
    }
}
