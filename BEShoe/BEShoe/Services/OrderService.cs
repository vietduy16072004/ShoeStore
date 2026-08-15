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

namespace BEShoe.Services
{
    public class OrderService : IOrderService
    {
        private readonly ApplicationDbContext _context;
        private readonly GhnService _ghnService;

        public OrderService(ApplicationDbContext context, GhnService ghnService)
        {
            _context = context;
            _ghnService = ghnService;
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
                WarrantyMonths = o.WarrantyMonths,
                WarrantyExpiresAt = o.OrderDate.AddMonths(o.WarrantyMonths)
            }).ToListAsync();
        }

        // ================== 2. ADMIN & USER: LẤY CHI TIẾT ĐƠN HÀNG ==================
        public async Task<(bool Success, string Message, OrderDetailResponseDto? Data)> GetOrderDetailAsync(long orderId, Guid? userId = null)
        {
            var query = _context.Orders
                .Include(o => o.AppUser)
                .Include(o => o.Shipment)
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

            var dto = new OrderDetailResponseDto
            {
                Order_Id = order.Order_Id,
                OrderDate = order.OrderDate,
                Fullname = order.Fullname,
                Email = order.Email,
                Totalprice = order.Totalprice,
                Status = order.Status.ToString(),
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
                    ReturnWindowDays = od.ProductDetails?.Product?.ReturnWindowDays ?? 7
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
            var order = await _context.Orders.FirstOrDefaultAsync(o => o.Order_Id == orderId);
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

            order.Status = newStatus;
            if (newStatus == Status.Success && !order.DeliveredAt.HasValue)
            {
                order.DeliveredAt = DateTime.Now;
            }
            if (newStatus == Status.Canceled)
            {
                await ReverseVoucherUsageAsync(orderId);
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
                WarrantyMonths = o.WarrantyMonths,
                WarrantyExpiresAt = o.OrderDate.AddMonths(o.WarrantyMonths)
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

            if (order.Status is not (Status.InProgress or Status.Confirmed or Status.Shipping))
                return (false, "Không thể hủy đơn hàng ở trạng thái hiện tại.");

            var affectedProductIds = new HashSet<int>();

            // Hoàn trả số lượng vào tồn kho (ProductDetails)
            if (order.OrderDetails != null)
            {
                foreach (var item in order.OrderDetails)
                {
                    if (item.ProductDetails != null)
                    {
                        item.ProductDetails.Quantity += item.Quantity;
                        _context.ProductDetails.Update(item.ProductDetails);
                        affectedProductIds.Add(item.ProductDetails.Product_Id);
                    }
                }
            }

            // Chuyển trạng thái đơn thành Canceled
            order.Status = Status.Canceled;
            await ReverseVoucherUsageAsync(orderId);
            await _context.SaveChangesAsync();

            // Cập nhật lại Trạng thái Sản phẩm chính (Selling / OutOfStock)
            foreach (var productId in affectedProductIds)
            {
                await CheckAndUpdateProductStatus(productId);
            }

            return (true, "Đơn hàng đã được hủy và hoàn số lượng về kho thành công.");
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
