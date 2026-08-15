using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace BEShoe.Services.ExternalServices
{
    public class GeminiApiService
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiKey;
        private readonly string _baseUrl;

        public GeminiApiService(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _apiKey = configuration["Gemini:ApiKey"] ?? string.Empty;
            _baseUrl = configuration["Gemini:BaseUrl"] ?? string.Empty;
        }

        public async Task<string> GetAIResponseAsync(string userMessage, string productContext, string eventContext)
        {
            // Cập nhật Prompt để AI nhận biết và tư vấn khuyến mãi
            string promptContext = $@"Bạn là nhân viên tư vấn CSKH thân thiện của shop giày BShoe.
            NGUYÊN TẮC BẮT BUỘC:
            1. CHỈ tư vấn dựa trên thông tin bên dưới, TUYỆT ĐỐI KHÔNG tự bịa ra thông tin.
               - SẢN PHẨM: {productContext}
               - KHUYẾN MÃI: {eventContext}
            2. CHỈ giới thiệu sản phẩm hoặc khuyến mãi khi khách hàng chủ động hỏi mua, tìm kiếm hoặc nhờ gợi ý.
            3. QUY TẮC HIỂN THỊ THẺ BẮT BUỘC:
               - Khi gợi ý sản phẩm, chèn thẻ: [PRODUCT_CARD:Mã_Sản_Phẩm]
               - Khi nhắc đến khuyến mãi, chèn thẻ: [EVENT_CARD:Mã_Sự_Kiện]
            4. TUYỆT ĐỐI KHÔNG dùng ký tự Markdown (*, **, #). Chỉ dùng văn bản thuần túy (Plan text).
            Khách hỏi: {userMessage}";

            var requestBody = new
            {
                contents = new[]
                {
                    new { parts = new[] { new { text = promptContext } } }
                }
            };

            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var url = _baseUrl;

            try
            {
                var request = new HttpRequestMessage(HttpMethod.Post, url);
                request.Headers.Add("x-goog-api-key", _apiKey);
                request.Content = content;

                var response = await _httpClient.SendAsync(request);

                if (response.IsSuccessStatusCode)
                {
                    var responseJson = await response.Content.ReadAsStringAsync();
                    using var doc = JsonDocument.Parse(responseJson);
                    var root = doc.RootElement;

                    if (root.TryGetProperty("candidates", out var candidates) && candidates.GetArrayLength() > 0)
                    {
                        var firstCandidate = candidates[0];
                        if (firstCandidate.TryGetProperty("content", out var contentObj) &&
                            contentObj.TryGetProperty("parts", out var parts) && parts.GetArrayLength() > 0)
                        {
                            return parts[0].GetProperty("text").GetString() ?? "Xin lỗi, tôi chưa hiểu rõ ý bạn.";
                        }
                    }
                    return "Phân tích JSON từ Google thất bại.";
                }

                if (response.StatusCode == System.Net.HttpStatusCode.ServiceUnavailable)
                {
                    return "Dạ hiện tại có quá nhiều khách hàng đang cần tư vấn nên hệ thống AI đang hơi quá tải một chút. Bạn chờ khoảng 1 phút rồi nhắn lại nhé!";
                }

                if (response.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
                {
                    return "Dạ bạn thao tác hơi nhanh rồi ạ! Hệ thống đang cần nghỉ ngơi 1 phút, bạn vui lòng đợi rồi nhắn lại cho shop nhé!";
                }

                var errorBody = await response.Content.ReadAsStringAsync();
                return $"[BÁO LỖI CHO DEV] Google từ chối với mã: {response.StatusCode}. Chi tiết: {errorBody}";
            }
            catch (Exception ex)
            {
                return $"[BÁO LỖI CHO DEV] Lỗi mạng nội bộ: {ex.Message}";
            }
        }
    }
}
