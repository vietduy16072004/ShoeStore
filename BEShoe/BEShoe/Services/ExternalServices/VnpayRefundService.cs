using BEShoe.DTO;
using BEShoe.Interfaces;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;

namespace BEShoe.Services.ExternalServices
{
    public class VnpayRefundService : IVnpayRefundService
    {
        private const string DefaultRefundApiUrl = "https://sandbox.vnpayment.vn/merchant_webapi/api/transaction";
        private readonly HttpClient _httpClient;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IConfiguration _configuration;

        public VnpayRefundService(
            HttpClient httpClient,
            IHttpContextAccessor httpContextAccessor,
            IConfiguration configuration)
        {
            _httpClient = httpClient;
            if (!_httpClient.DefaultRequestHeaders.UserAgent.Any())
            {
                _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("BEShoe/1.0");
            }
            _httpContextAccessor = httpContextAccessor;
            _configuration = configuration;
        }

        public async Task<VnpayRefundResultDto> RefundFullPaymentAsync(VnpayRefundRequestDto request)
        {
            var tmnCode = RequireConfiguration("Vnpay:TmnCode");
            var hashSecret = RequireConfiguration("Vnpay:HashSecret");
            var version = _configuration["Vnpay:Version"] ?? "2.1.0";
            var apiUrl = _configuration["Vnpay:RefundApiUrl"] ?? DefaultRefundApiUrl;
            var createDate = ToVnpayDate(DateTime.UtcNow);
            var amount = decimal.ToInt64(request.Amount * 100m).ToString(CultureInfo.InvariantCulture);
            var ipAddress = GetIpAddress();
            var orderInfo = $"Hoan tien don hang {request.OrderId}";

            var checksumData = string.Join("|", new[]
            {
                request.RequestId,
                version,
                "refund",
                tmnCode,
                "02",
                request.MerchantTransactionReference,
                amount,
                request.VnpayTransactionNo,
                request.TransactionDate,
                request.CreatedBy,
                createDate,
                ipAddress,
                orderInfo
            });

            var payload = new RefundApiRequest
            {
                RequestId = request.RequestId,
                Version = version,
                Command = "refund",
                TmnCode = tmnCode,
                TransactionType = "02",
                TxnRef = request.MerchantTransactionReference,
                Amount = amount,
                OrderInfo = orderInfo,
                TransactionNo = request.VnpayTransactionNo,
                TransactionDate = request.TransactionDate,
                CreateBy = request.CreatedBy,
                CreateDate = createDate,
                IpAddress = ipAddress,
                SecureHash = ComputeHmacSha512(hashSecret, checksumData)
            };

            try
            {
                using var response = await _httpClient.PostAsJsonAsync(apiUrl, payload);
                if (!response.IsSuccessStatusCode)
                {
                    return Failed($"VNPay Refund API trả về HTTP {(int)response.StatusCode}.");
                }

                var result = await response.Content.ReadFromJsonAsync<RefundApiResponse>();
                if (result == null)
                {
                    return Failed("VNPay Refund API không trả về dữ liệu hợp lệ.");
                }

                if (!IsValidResponseSignature(result, hashSecret))
                {
                    return Failed("Chữ ký phản hồi hoàn tiền từ VNPay không hợp lệ.", result.ResponseCode, result.TransactionStatus);
                }

                var accepted = result.ResponseCode is "00" or "94";
                return new VnpayRefundResultDto
                {
                    Accepted = accepted,
                    ResponseCode = result.ResponseCode ?? string.Empty,
                    TransactionStatus = result.TransactionStatus ?? string.Empty,
                    Message = ResolveMessage(result),
                    RefundTransactionNo = result.TransactionNo
                };
            }
            catch (Exception ex)
            {
                return Failed($"Không thể kết nối VNPay Refund API: {ex.Message}");
            }
        }

        private bool IsValidResponseSignature(RefundApiResponse response, string hashSecret)
        {
            if (string.IsNullOrWhiteSpace(response.SecureHash)) return false;

            var checksumData = string.Join("|", new[]
            {
                response.ResponseId ?? string.Empty,
                response.Command ?? string.Empty,
                response.ResponseCode ?? string.Empty,
                response.Message ?? string.Empty,
                response.TmnCode ?? string.Empty,
                response.TxnRef ?? string.Empty,
                response.Amount ?? string.Empty,
                response.BankCode ?? string.Empty,
                response.PayDate ?? string.Empty,
                response.TransactionNo ?? string.Empty,
                response.TransactionType ?? string.Empty,
                response.TransactionStatus ?? string.Empty,
                response.OrderInfo ?? string.Empty
            });

            var expected = ComputeHmacSha512(hashSecret, checksumData);
            return CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(expected.ToLowerInvariant()),
                Encoding.ASCII.GetBytes(response.SecureHash.ToLowerInvariant()));
        }

        private static string ResolveMessage(RefundApiResponse response)
        {
            if (!string.IsNullOrWhiteSpace(response.Message)) return response.Message;
            return response.ResponseCode switch
            {
                "00" => "VNPay đã tiếp nhận yêu cầu hoàn tiền.",
                "91" => "VNPay không tìm thấy giao dịch cần hoàn.",
                "94" => "Giao dịch đã có yêu cầu hoàn tiền và đang được VNPay xử lý.",
                "95" => "VNPay từ chối hoàn vì giao dịch thanh toán không thành công.",
                "97" => "Chữ ký yêu cầu hoàn tiền không hợp lệ.",
                _ => "VNPay từ chối yêu cầu hoàn tiền."
            };
        }

        private static VnpayRefundResultDto Failed(
            string message,
            string? responseCode = null,
            string? transactionStatus = null) => new()
        {
            Accepted = false,
            ResponseCode = responseCode ?? string.Empty,
            TransactionStatus = transactionStatus ?? string.Empty,
            Message = message
        };

        private string GetIpAddress()
        {
            var address = _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress;
            if (address == null || IPAddress.IsLoopback(address)) return "127.0.0.1";
            return address.MapToIPv4().ToString();
        }

        private string RequireConfiguration(string key) =>
            _configuration[key] ?? throw new InvalidOperationException($"Thiếu cấu hình {key}.");

        private static string ToVnpayDate(DateTime utcDateTime) =>
            TimeZoneInfo.ConvertTimeBySystemTimeZoneId(utcDateTime, "SE Asia Standard Time")
                .ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);

        private static string ComputeHmacSha512(string secret, string data)
        {
            using var hmac = new HMACSHA512(Encoding.UTF8.GetBytes(secret));
            return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(data))).ToLowerInvariant();
        }

        private sealed class RefundApiRequest
        {
            [JsonPropertyName("vnp_RequestId")] public string RequestId { get; set; } = string.Empty;
            [JsonPropertyName("vnp_Version")] public string Version { get; set; } = string.Empty;
            [JsonPropertyName("vnp_Command")] public string Command { get; set; } = string.Empty;
            [JsonPropertyName("vnp_TmnCode")] public string TmnCode { get; set; } = string.Empty;
            [JsonPropertyName("vnp_TransactionType")] public string TransactionType { get; set; } = string.Empty;
            [JsonPropertyName("vnp_TxnRef")] public string TxnRef { get; set; } = string.Empty;
            [JsonPropertyName("vnp_Amount")] public string Amount { get; set; } = string.Empty;
            [JsonPropertyName("vnp_OrderInfo")] public string OrderInfo { get; set; } = string.Empty;
            [JsonPropertyName("vnp_TransactionNo")] public string TransactionNo { get; set; } = string.Empty;
            [JsonPropertyName("vnp_TransactionDate")] public string TransactionDate { get; set; } = string.Empty;
            [JsonPropertyName("vnp_CreateBy")] public string CreateBy { get; set; } = string.Empty;
            [JsonPropertyName("vnp_CreateDate")] public string CreateDate { get; set; } = string.Empty;
            [JsonPropertyName("vnp_IpAddr")] public string IpAddress { get; set; } = string.Empty;
            [JsonPropertyName("vnp_SecureHash")] public string SecureHash { get; set; } = string.Empty;
        }

        private sealed class RefundApiResponse
        {
            [JsonPropertyName("vnp_ResponseId")] public string? ResponseId { get; set; }
            [JsonPropertyName("vnp_Command")] public string? Command { get; set; }
            [JsonPropertyName("vnp_ResponseCode")] public string? ResponseCode { get; set; }
            [JsonPropertyName("vnp_Message")] public string? Message { get; set; }
            [JsonPropertyName("vnp_TmnCode")] public string? TmnCode { get; set; }
            [JsonPropertyName("vnp_TxnRef")] public string? TxnRef { get; set; }
            [JsonPropertyName("vnp_Amount")] public string? Amount { get; set; }
            [JsonPropertyName("vnp_BankCode")] public string? BankCode { get; set; }
            [JsonPropertyName("vnp_PayDate")] public string? PayDate { get; set; }
            [JsonPropertyName("vnp_TransactionNo")] public string? TransactionNo { get; set; }
            [JsonPropertyName("vnp_TransactionType")] public string? TransactionType { get; set; }
            [JsonPropertyName("vnp_TransactionStatus")] public string? TransactionStatus { get; set; }
            [JsonPropertyName("vnp_OrderInfo")] public string? OrderInfo { get; set; }
            [JsonPropertyName("vnp_SecureHash")] public string? SecureHash { get; set; }
        }
    }
}
