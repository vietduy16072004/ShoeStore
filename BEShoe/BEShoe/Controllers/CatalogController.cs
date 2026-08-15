using BEShoe.Services;
using Microsoft.AspNetCore.Mvc;

using BEShoe.Interfaces;

namespace BEShoe.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CatalogController : ControllerBase
    {
        private readonly ICatalogService _catalogService;

        public CatalogController(ICatalogService catalogService)
        {
            _catalogService = catalogService;
        }

        [HttpGet("products")]
        public async Task<IActionResult> GetProducts([FromQuery] string? search, [FromQuery] int? brandId, [FromQuery] int? categoryId, [FromQuery] decimal? minPrice, [FromQuery] decimal? maxPrice, [FromQuery] int page = 1, [FromQuery] int pageSize = 9)
        {
            var data = await _catalogService.GetProductsAsync(search, brandId, categoryId, minPrice, maxPrice, page, pageSize);
            return Ok(new { success = true, data });
        }

        [HttpGet("sale-events")]
        public async Task<IActionResult> GetActiveSaleEvents()
        {
            var data = await _catalogService.GetActiveSaleEventsAsync();
            return Ok(new { success = true, data });
        }

    }
}
