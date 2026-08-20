using BEShoe.Data;
using BEShoe.DTO;
using BEShoe.Enums;
using BEShoe.Interfaces;
using BEShoe.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using BEShoe.Services.ExternalServices;
using System.Globalization;

namespace BEShoe.Services
{
    public class OrderService : IOrderService
    {
        private readonly ApplicationDbContext _context;
        private readonly GhnService _ghnService;
        private readonly IVnpayRefundService _vnpayRefundService;

        public OrderService(
            ApplicationDbContext context,
            GhnService ghnService,
            IVnpayRefundService vnpayRefundService)
        {
            _context = context;
            _ghnService = ghnService;
            _vnpayRefundService = vnpayRefundService;
        }

        // ================== 1. ADMIN: LẤY DANH SÁCH ĐƠN HÀNG ==================
        public async Task<IEnumerable<OrderListResponseDto>> GetAdminOrdersAsync(string? searchString, DateTime? fromDate, DateTime? toDate)
        {
            var query = _context.Orders.Include(o => o.AppUser).AsQueryable();

            if (!string.IsNullOrEmpty(searchString))
            {
                string search = searchString.ToLower();
                query = query.Where(o => (o.AppUser != null && o.AppUser.Username.ToLower().Contains(search))
                                      || (o.Email != null && o.Email.ToLower().Contains(search)));
            }

            if (fromDate.HasValue)
            {
                query = query.Where(o => o.OrderDate >= fromDate.Value);
            }

            if (toDate.HasValue)
            {
                var endDate = toDate.Value.Date.AddDays(1).AddTicks(-1);
                query = query.Where(o => o.OrderDate <= endDate);
            }

            return await query.OrderByDescending(o => o.OrderDate).Select(o => new OrderListResponseDto
            {
                Order_Id = o.Order_Id,
                OrderDate = o.OrderDate,
                Fullname = o.Fullname,
                Email = o.Email,
                Totalprice = o.Totalprice,
                Status = o.Status.ToString(),
                ReturnWindowDays = o.ReturnWindowDays,
                WarrantyMonths = o.WarrantyMonths,
                WarrantyExpiresAt = o.OrderDate.AddMonths(o.WarrantyMonths),
                RefundStatus = o.VnpayRefundTransactions
                    .OrderByDescending(refund => refund.RequestedAt)
                    .Select(refund => refund.Status == VnpayRefundStatus.Completed ? "Completed"
                        : refund.Status == VnpayRefundStatus.Processing ? "Processing"
                        : refund.Status == VnpayRefundStatus.Rejected ? "Rejected"
                        : refund.Status == VnpayRefundStatus.Failed ? "Failed"
                        : "Pending")
                    .FirstOrDefault(),
                RefundAmount = o.VnpayRefundTransactions
                    .OrderByDescending(refund => refund.RequestedAt)
                    .Select(refund => (decimal?)refund.Amount)
                    .FirstOrDefault(),
                RefundMessage = o.VnpayRefundTransactions
                    .OrderByDescending(refund => refund.RequestedAt)
                    .Select(refund => refund.ResponseMessage)
                    .FirstOrDefault()
            }).ToListAsync();
        }

        // ================== 2. ADMIN & USER: LẤY CHI TIẾT ĐƠN HÀNG ==================
        public async Task<(bool Success, string Message, OrderDetailResponseDto? Data)> GetOrderDetailAsync(long orderId, Guid? userId = null)
        {
            var query = _context.Orders
                .Include(o => o.AppUser)
                .Include(o => o.Shipment)
                .Include(o => o.VnpayRefundTransactions)
                .Include(o => o.OrderDetails!)
                    .ThenInclude(od => od.ProductDetails!)
                        .ThenInclude(pd => pd.Product)
                .Include(o => o.OrderDetails!)
                    .ThenInclude(od => od.ProductDetails!)
                        .ThenInclude(pd => pd.Size)
                .Include(o => o.OrderDetails!)
                    .ThenInclude(od => od.ProductDetails!)
                        .ThenInclude(pd => pd.Variant)
                .AsQueryable();

            // Nếu user gọi API, chỉ cho phép xem đơn hàng của chính user đó
            if (userId.HasValue)
            {
                query = query.Where(o => o.User_Id == userId.Value);
            }

            var order = await query.FirstOrDefaultAsync(o => o.Order_Id == orderId);

            if (order == null) return (false, "Không tìm thấy đơn hàng.", null);

            var latestRefund = order.VnpayRefundTransactions
                .OrderByDescending(refund => refund.RequestedAt)
                .FirstOrDefault();

            var dto = new OrderDetailResponseDto
            {
                Order_Id = order.Order_Id,
                OrderDate = order.OrderDate,
                Fullname = order.Fullname,
                Email = order.Email,
                Totalprice = order.Totalprice,
                Status = order.Status.ToString(),
                ReturnWindowDays = order.ReturnWindowDays,
                WarrantyMonths = order.WarrantyMonths,
                WarrantyExpiresAt = order.OrderDate.AddMonths(order.WarrantyMonths),
                Address = order.Address,
                PhoneNumber = order.PhoneNumber,
                ShippingFee = order.ShippingFee,
                Subtotal = order.Subtotal,
                VoucherCode = order.VoucherCode,
                VoucherDiscount = order.VoucherDiscount,
                Note = order.Note,
                VnpayTxnRef = order.VnpayTxnRef,
                RefundStatus = latestRefund?.Status.ToString(),
                RefundAmount = latestRefund?.Amount,
                RefundMessage = latestRefund?.ResponseMessage,
                ShipmentId = order.Shipment?.Shipment_Id,
                TrackingCode = order.Shipment?.TrackingCode,
                DeliveredAt = order.DeliveredAt,
                Items = order.OrderDetails?.Select(od => new OrderItemDto
                {
                    OrderDetail_Id = od.OrderDetail_Id,
                    ProductDetail_Id = od.ProductDetail_Id,
                    Quantity = od.Quantity,
                    Price = od.Price,
                    Product_Name = od.ProductDetails?.Product?.Product_Name ?? "Sản phẩm không xác định",
                    ImageUrl = od.ProductDetails?.Product?.ImageUrl,
                    Size_Name = od.ProductDetails?.Size?.Size_Name,
                    Variants_Name = od.ProductDetails?.Variant?.Variants_Name,
                    ReturnWindowDays = order.ReturnWindowDays
                }).ToList() ?? new List<OrderItemDto>()
            };

            return (true, "Thành công", dto);
        }

        // ================== 3. ADMIN: ĐẨY ĐƠN HÀNG LÊN GHN ==================
        public async Task<(bool Success, string Message)> PushToGHNAsync(long orderId)
        {
            var order = await _context.Orders
                .Include(o => o.Shipment)
                .Include(o => o.OrderDetails!)
                    .ThenInclude(od => od.ProductDetails!)
                        .ThenInclude(pd => pd.Product)
                .FirstOrDefaultAsync(o => o.Order_Id == orderId);

            if (order == null) return (false, "Không tìm thấy đơn hàng");
            if (order.OrderDetails == null || !order.OrderDetails.Any()) return (false, "Đơn hàng không có sản phẩm");
            if (order.Shipment != null) return (false, "Đơn hàng này đã có vận đơn.");
            if (order.Status != Status.Confirmed) return (false, "Chỉ có thể tạo vận đơn cho đơn hàng đã xác nhận.");

            // Gọi API GHN
            string resultJson = await _ghnService.CreateShippingOrder(order, order.OrderDetails.ToList());

            using var doc = JsonDocument.Parse(resultJson);
            var root = doc.RootElement;

            if (root.TryGetProperty("code", out var codeProp) && codeProp.GetInt32() == 200)
            {
                var data = root.GetProperty("data");
                string orderCode = data.GetProperty("order_code").GetString()!;

                string? expectedTimeStr = data.TryGetProperty("expected_delivery_time", out var timeProp) ? timeProp.GetString() : null;
                DateTime expectedTime = !string.IsNullOrEmpty(expectedTimeStr) ? DateTime.Parse(expectedTimeStr) : DateTime.Now.AddDays(3);
                decimal totalFee = data.GetProperty("total_fee").GetDecimal();

                await using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    var carrier = await GetOrCreateGhnCarrierAsync();

                    // 3.1. Lưu thông tin Vận Đơn (Shipment)
                    var shipment = new Shipment
                    {
                        Order_Id = order.Order_Id,
                        Carrier_Id = carrier.Carrier_Id,
                        TrackingCode = orderCode,
                        ExpectedDeliveryTime = expectedTime,
                        ActualShippingFee = totalFee
                    };

                    _context.Shipments.Add(shipment);
                    await _context.SaveChangesAsync(); // Cần save để sinh ra Shipment_Id

                    // 3.2. Lưu Lịch sử Hành trình ban đầu (HistoryShipping)
                    var history = new HistoryShipping
                    {
                        Shipment_Id = shipment.Shipment_Id,
                        Status = "ReadyToPick",
                        Description = "Đã tạo đơn hàng thành công trên hệ thống GHN",
                        Location = "Kho Shop",
                        Timestamp = DateTime.Now
                    };

                    _context.HistoryShippings.Add(history);

                    // 3.3. Cập nhật trạng thái đơn hàng thành Đang giao
                    order.Status = Status.Shipping;

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                }
                catch (DbUpdateException)
                {
                    await transaction.RollbackAsync();
                    return (false, "Không thể lưu vận đơn. Vui lòng kiểm tra dữ liệu nhà vận chuyển GHN và đơn hàng.");
                }

                return (true, $"Tạo vận đơn thành công! Mã GHN: {orderCode}");
            }

            // Xử lý lỗi trả về từ GHN
            string msg = root.TryGetProperty("message", out var msgProp) ? msgProp.GetString()! : "Lỗi từ GHN";
            return (false, $"Lỗi đẩy đơn lên GHN: {msg}");
        }

        private async Task<Carrier> GetOrCreateGhnCarrierAsync()
        {
            const string carrierName = "Giao Hàng Nhanh";
            const string apiBaseUrl = "https://online-gateway.ghn.vn/shiip/public-api/";
            const string token = "87be71c5-d76d-11f0-a448-c68721012825";
            const string shopId = "6163003";

            var carrier = await _context.Carriers.FirstOrDefaultAsync(c => c.CarrierName == carrierName);
            if (carrier != null)
            {
                return carrier;
            }

            carrier = new Carrier
            {
                CarrierName = carrierName,
                ApiBaseUrl = apiBaseUrl,
                Token = token,
                ShopId = shopId,
                IsActive = true
            };

            _context.Carriers.Add(carrier);
            await _context.SaveChangesAsync();

            return carrier;
        }

        // ================== 4. ADMIN: CẬP NHẬT TRẠNG THÁI ĐƠN HÀNG THỦ CÔNG ==================
        public async Task<(bool Success, string Message)> UpdateStatusAsync(long orderId, Status newStatus)
        {
            var order = await _context.Orders
                .Include(o => o.OrderDetails!)
                    .ThenInclude(detail => detail.ProductDetails)
                .FirstOrDefaultAsync(o => o.Order_Id == orderId);
            if (order == null) return (false, "Không tìm thấy đơn hàng");

            bool isAllowed = false;

            // Logic cho phép chuyển đổi trạng thái
            if (order.Status == Status.InProgress && (newStatus == Status.Confirmed || newStatus == Status.Canceled))
                isAllowed = true;
            else if (order.Status == Status.Confirmed && newStatus == Status.Shipping)
                isAllowed = true;
            else if (order.Status == Status.Shipping && newStatus == Status.Success)
                isAllowed = true;

            if (!isAllowed)
                return (false, $"Không thể chuyển từ trạng thái {order.Status} sang {newStatus}!");

            if (newStatus == Status.Canceled)
            {
                return await CancelOrderCoreAsync(order, "admin");
            }

            order.Status = newStatus;
            if (newStatus == Status.Success && !order.DeliveredAt.HasValue)
            {
                order.DeliveredAt = DateTime.Now;
            }
            await _context.SaveChangesAsync();
            return (true, "Cập nhật trạng thái đơn hàng thành công!");
        }

        // ================== 5. USER: LẤY LỊCH SỬ ĐƠN HÀNG ==================
        public async Task<IEnumerable<OrderListResponseDto>> GetUserOrdersHistoryAsync(Guid userId, DateTime? fromDate, DateTime? toDate)
        {
            var query = _context.Orders.Where(o => o.User_Id == userId).AsQueryable();

            if (fromDate.HasValue)
            {
                query = query.Where(o => o.OrderDate >= fromDate.Value);
            }
            if (toDate.HasValue)
            {
                var endDate = toDate.Value.Date.AddDays(1).AddTicks(-1);
                query = query.Where(o => o.OrderDate <= endDate);
            }

            return await query.OrderByDescending(o => o.OrderDate).Select(o => new OrderListResponseDto
            {
                Order_Id = o.Order_Id,
                OrderDate = o.OrderDate,
                Fullname = o.Fullname,
                Email = o.Email,
                Totalprice = o.Totalprice,
                Status = o.Status.ToString(),
                ReturnWindowDays = o.ReturnWindowDays,
                WarrantyMonths = o.WarrantyMonths,
                WarrantyExpiresAt = o.OrderDate.AddMonths(o.WarrantyMonths),
                RefundStatus = o.VnpayRefundTransactions
                    .OrderByDescending(refund => refund.RequestedAt)
                    .Select(refund => refund.Status == VnpayRefundStatus.Completed ? "Completed"
                        : refund.Status == VnpayRefundStatus.Processing ? "Processing"
                        : refund.Status == VnpayRefundStatus.Rejected ? "Rejected"
                        : refund.Status == VnpayRefundStatus.Failed ? "Failed"
                        : "Pending")
                    .FirstOrDefault(),
                RefundAmount = o.VnpayRefundTransactions
                    .OrderByDescending(refund => refund.RequestedAt)
                    .Select(refund => (decimal?)refund.Amount)
                    .FirstOrDefault(),
                RefundMessage = o.VnpayRefundTransactions
                    .OrderByDescending(refund => refund.RequestedAt)
                    .Select(refund => refund.ResponseMessage)
                    .FirstOrDefault()
            }).ToListAsync();
        }

        // ================== 6. USER: HỦY ĐƠN HÀNG & HOÀN KHO ==================
        public async Task<(bool Success, string Message)> CancelOrderAsync(long orderId, Guid userId)
        {
            var order = await _context.Orders
                .Include(o => o.OrderDetails!)
                    .ThenInclude(od => od.ProductDetails)
                .FirstOrDefaultAsync(o => o.Order_Id == orderId && o.User_Id == userId);

            if (order == null) return (false, "Không tìm thấy đơn hàng.");

            if (order.Status == Status.Canceled)
                return (true, "Đơn hàng đã được hủy trước đó.");

            if (order.Status is not (Status.InProgress or Status.Confirmed or Status.Shipping))
                return (false, "Không thể hủy đơn hàng ở trạng thái hiện tại.");

            return await CancelOrderCoreAsync(order, "CUSTOMER");
        }

        private async Task<(bool Success, string Message)> CancelOrderCoreAsync(Order order, string createdBy)
        {
            var refundMessage = string.Empty;
            if (!string.IsNullOrWhiteSpace(order.VnpayTxnRef))
            {
                var refund = await EnsureVnpayRefundAcceptedAsync(order, createdBy);
                if (!refund.Success) return (false, refund.Message);
                refundMessage = refund.Message;
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var affectedProductIds = new HashSet<int>();
                if (order.OrderDetails != null)
                {
                    foreach (var item in order.OrderDetails)
                    {
                        if (item.ProductDetails == null) continue;

                        item.ProductDetails.Quantity += item.Quantity;
                        _context.ProductDetails.Update(item.ProductDetails);
                        affectedProductIds.Add(item.ProductDetails.Product_Id);
                    }
                }

                order.Status = Status.Canceled;
                await ReverseVoucherUsageAsync(order.Order_Id);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                foreach (var productId in affectedProductIds)
                {
                    await CheckAndUpdateProductStatus(productId);
                }

                const string canceledMessage = "Đơn hàng đã được hủy và hoàn số lượng về kho thành công.";
                return (true, string.IsNullOrWhiteSpace(refundMessage)
                    ? canceledMessage
                    : $"{canceledMessage} {refundMessage}");
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return (false, $"Không thể hoàn tất việc hủy đơn hàng: {ex.Message}");
            }
        }

        private async Task<(bool Success, string Message)> EnsureVnpayRefundAcceptedAsync(
            Order order,
            string createdBy)
        {
            var session = await _context.VnpayCheckoutSessions
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.Order_Id == order.Order_Id);

            if (session == null)
            {
                return (false, "Không thể hoàn tiền vì không tìm thấy phiên thanh toán VNPay của đơn hàng.");
            }

            var paymentTransactionNo = session.TransactionNo ?? order.VnpayTxnRef;
            if (string.IsNullOrWhiteSpace(paymentTransactionNo))
            {
                return (false, "Không thể hoàn tiền vì đơn hàng thiếu mã giao dịch VNPay.");
            }

            var refundTransaction = await _context.VnpayRefundTransactions
                .OrderByDescending(refund => refund.RequestedAt)
                .FirstOrDefaultAsync(refund => refund.Order_Id == order.Order_Id);

            if (refundTransaction?.Status is VnpayRefundStatus.Processing or VnpayRefundStatus.Completed)
            {
                return (true, refundTransaction.Status == VnpayRefundStatus.Completed
                    ? "Giao dịch VNPay đã được hoàn tiền."
                    : "VNPay đã tiếp nhận yêu cầu hoàn tiền và đang xử lý.");
            }

            if (refundTransaction?.Status != VnpayRefundStatus.Pending)
            {
                refundTransaction = new VnpayRefundTransaction
                {
                    Order_Id = order.Order_Id,
                    RequestId = CreateRefundRequestId(),
                    MerchantTransactionReference = session.PaymentId.ToString(CultureInfo.InvariantCulture),
                    VnpayPaymentTransactionNo = paymentTransactionNo,
                    Amount = order.Totalprice,
                    TransactionType = "02",
                    Status = VnpayRefundStatus.Pending,
                    CreatedBy = createdBy,
                    RequestedAt = DateTime.UtcNow
                };
                _context.VnpayRefundTransactions.Add(refundTransaction);
                await _context.SaveChangesAsync();
            }

            var transactionDate = string.IsNullOrWhiteSpace(session.TransactionDate)
                ? ToVnpayDate(session.CreatedAt)
                : session.TransactionDate;
            var result = await _vnpayRefundService.RefundFullPaymentAsync(new VnpayRefundRequestDto
            {
                OrderId = order.Order_Id,
                RequestId = refundTransaction.RequestId,
                MerchantTransactionReference = refundTransaction.MerchantTransactionReference,
                VnpayTransactionNo = refundTransaction.VnpayPaymentTransactionNo,
                TransactionDate = transactionDate,
                Amount = refundTransaction.Amount,
                CreatedBy = refundTransaction.CreatedBy
            });

            refundTransaction.ResponseCode = result.ResponseCode;
            refundTransaction.TransactionStatus = result.TransactionStatus;
            refundTransaction.ResponseMessage = result.Message;
            refundTransaction.VnpayRefundTransactionNo = result.RefundTransactionNo;
            refundTransaction.ProcessedAt = DateTime.UtcNow;
            refundTransaction.Status = ResolveRefundStatus(result);
            await _context.SaveChangesAsync();

            return result.Accepted
                ? (true, refundTransaction.Status == VnpayRefundStatus.Completed
                    ? "VNPay xác nhận giao dịch đã được hoàn tiền."
                    : "VNPay đã tiếp nhận yêu cầu hoàn tiền và đang xử lý.")
                : (false, $"Không thể hủy đơn vì VNPay chưa tiếp nhận yêu cầu hoàn tiền: {result.Message}");
        }

        private static VnpayRefundStatus ResolveRefundStatus(VnpayRefundResultDto result)
        {
            if (result.Accepted && result.TransactionStatus == "00") return VnpayRefundStatus.Completed;
            if (result.Accepted) return VnpayRefundStatus.Processing;
            if (result.TransactionStatus == "09") return VnpayRefundStatus.Rejected;
            return VnpayRefundStatus.Failed;
        }

        private static string CreateRefundRequestId()
        {
            var suffix = Guid.NewGuid().ToString("N")[..16];
            return $"RF{DateTime.UtcNow:yyyyMMddHHmmss}{suffix}";
        }

        private static string ToVnpayDate(DateTime dateTime)
        {
            var utc = dateTime.Kind == DateTimeKind.Utc ? dateTime : dateTime.ToUniversalTime();
            return TimeZoneInfo.ConvertTimeBySystemTimeZoneId(utc, "SE Asia Standard Time")
                .ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
        }

        // ================== HÀM PHỤ TRỢ NỘI BỘ ==================
        private async Task ReverseVoucherUsageAsync(long orderId)
        {
            var usage = await _context.VoucherUsages
                .FirstOrDefaultAsync(item => item.Order_Id == orderId && !item.IsReversed);
            if (usage == null) return;

            usage.IsReversed = true;
            usage.ReversedAt = DateTime.Now;
        }

        private async Task CheckAndUpdateProductStatus(int productId)
        {
            // Lấy danh sách số lượng chi tiết thực tế của sản phẩm đó
            var details = await _context.ProductDetails
                .Where(pd => pd.Product_Id == productId)
                .AsNoTracking()
                .ToListAsync();

            var product = await _context.Products.FindAsync(productId);
            if (product == null) return;

            bool hasStock = details.Any(pd => pd.Quantity > 0);
            bool isChanged = false;

            // Nếu hết sạch hàng nhưng đang mở bán -> Tắt
            if (!hasStock && product.Status == StatusProduct.Selling)
            {
                product.Status = StatusProduct.OutOfStock;
                isChanged = true;
            }
            // Nếu có hàng trở lại (do hoàn kho) nhưng đang OutOfStock -> Bật lên Selling lại
            else if (hasStock && product.Status == StatusProduct.OutOfStock)
            {
                product.Status = StatusProduct.Selling;
                isChanged = true;
            }

            if (isChanged)
            {
                _context.Products.Update(product);
                await _context.SaveChangesAsync();
            }
        }
    }
}
