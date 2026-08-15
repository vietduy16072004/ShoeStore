using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using BEShoe.Services.ExternalServices;

namespace BEShoe.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class LocationController : ControllerBase
    {
        private readonly GhnService _ghnService;

        public LocationController(GhnService ghnService)
        {
            _ghnService = ghnService;
        }

        private object ParseGhnResponse(string jsonString)
        {
            try
            {
                using var doc = JsonDocument.Parse(jsonString);
                var root = doc.RootElement;
                if (root.TryGetProperty("data", out var dataProp))
                {
                    return dataProp.Clone(); // Trả về nội dung thực sự của GHN
                }
                return doc.RootElement.Clone();
            }
            catch { return new { }; }
        }

        [HttpGet("provinces")]
        public async Task<IActionResult> GetProvinces()
        {
            try
            {
                var json = await _ghnService.GetProvinces();
                return Ok(new { success = true, data = ParseGhnResponse(json) });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, message = $"Không thể tải danh sách tỉnh/thành phố: {ex.Message}" });
            }
        }

        [HttpGet("districts/{provinceId}")]
        public async Task<IActionResult> GetDistricts(int provinceId)
        {
            try
            {
                var json = await _ghnService.GetDistricts(provinceId);
                return Ok(new { success = true, data = ParseGhnResponse(json) });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, message = $"Không thể tải danh sách quận/huyện: {ex.Message}" });
            }
        }

        [HttpGet("wards/{districtId}")]
        public async Task<IActionResult> GetWards(int districtId)
        {
            try
            {
                var json = await _ghnService.GetWards(districtId);
                return Ok(new { success = true, data = ParseGhnResponse(json) });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, message = $"Không thể tải danh sách phường/xã: {ex.Message}" });
            }
        }

        [HttpGet("fee")]
        public async Task<IActionResult> CalculateFee([FromQuery] int districtId, [FromQuery] string wardCode, [FromQuery] int weightInGram = 500)
        {
            try
            {
                if (districtId <= 0 || string.IsNullOrWhiteSpace(wardCode))
                {
                    return BadRequest(new { success = false, message = "Vui lòng chọn đầy đủ quận/huyện và phường/xã để tính phí vận chuyển." });
                }

                decimal fee = await _ghnService.CalculateShippingFee(districtId, wardCode, weightInGram);
                return Ok(new { success = true, fee = fee });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, message = $"Không thể tính phí vận chuyển: {ex.Message}" });
            }
        }
    }
}
