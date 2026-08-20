using BEShoe.Data;
using BEShoe.DTO;
using BEShoe.Enums;
using BEShoe.Interfaces;
using BEShoe.Models;
using BEShoe.Services.ExternalServices;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Data;
using System.Text.Json;

namespace BEShoe.Services
{
    public class CheckoutService : ICheckoutService
    {
        private const string CartCheckoutMode = "cart";
        private const string BuyNowCheckoutMode = "buy-now";

        private readonly ApplicationDbContext _context;
        private readonly IServiceProvider _serviceProvider;
        private readonly IConfiguration _configuration;
        private readonly PriceService _priceService;
        private readonly IEmailService? _emailService;
        private readonly ILogger<CheckoutService>? _logger;
        private readonly IVoucherService? _voucherService;

        public CheckoutService(
            ApplicationDbContext context,
            IServiceProvider serviceProvider,
            IConfiguration configuration,
            PriceService? priceService = null,
            IEmailService? emailService = null,
            ILogger<CheckoutService>? logger = null,
            IVoucherService? voucherService = null)
        {
            _context = context;
            _serviceProvider = serviceProvider;
            _configuration = configuration;
            _priceService = priceService ?? new PriceService(context);
            _emailService = emailService;
            _logger = logger;
            _voucherService = voucherService;
        }

        public async Task<CheckoutResponseDto> ProcessCheckoutAsync(Guid userId, CheckoutRequestDto dto)
        {
            var cartItems = await _context.CartItems
                .Include(c => c.ProductDetail).ThenInclude(pd => pd.Product)
                .Where(c => c.User_Id == userId)
                .ToListAsync();

            if (!cartItems.Any())
            {
                return new CheckoutResponseDto { Success = false, Message = "Không có sản phẩm trong giỏ hàng!" };
            }

            var checkoutItems = cartItems
                .Where(item =>
                    item.Quantity > 0 &&
                    item.ProductDetail != null &&
                    item.ProductDetail.Quantity > 0 &&
                    item.Quantity <= item.ProductDetail.Quantity)
                .ToList();

            if (!checkoutItems.Any())
            {
                return new CheckoutResponseDto
                {
                    Success = false,
                    Message = "Giỏ hàng không có sản phẩm còn đủ tồn kho để thanh toán."
                };
            }

            var lines = checkoutItems.Select(item => new CheckoutLine
            {
                ProductDetail = item.ProductDetail!,
                Quantity = item.Quantity,
                UnitPrice = item.Price / item.Quantity
            }).ToList();

            return await ProcessPaymentAsync(userId, dto, lines, checkoutItems);
        }

        public async Task<CheckoutResponseDto> ProcessBuyNowAsync(Guid? userId, BuyNowCheckoutRequestDto dto)
        {
            var productDetail = await _context.ProductDetails
                .Include(detail => detail.Product)
                .FirstOrDefaultAsync(detail => detail.ProductDetail_Id == dto.ProductDetailId);

            if (productDetail?.Product == null)
            {
                return new CheckoutResponseDto { Success = false, Message = "Không tìm thấy cấu hình sản phẩm đã chọn." };
            }

            if (dto.Quantity <= 0)
            {
                return new CheckoutResponseDto { Success = false, Message = "Số lượng mua phải lớn hơn 0." };
            }

            if (productDetail.Quantity < dto.Quantity)
            {
                return new CheckoutResponseDto
                {
                    Success = false,
                    Message = $"Sản phẩm '{productDetail.Product.Product_Name}' chỉ còn {productDetail.Quantity} sản phẩm trong kho."
                };
            }

            var lines = new List<CheckoutLine>
            {
                new()
                {
                    ProductDetail = productDetail,
                    Quantity = dto.Quantity,
                    UnitPrice = _priceService.CalculateBestPrice(productDetail.Product_Id)
                }
            };

            return await ProcessPaymentAsync(userId, dto, lines, null);
        }

        private async Task<CheckoutResponseDto> ProcessPaymentAsync(
            Guid? userId,
            CheckoutRequestDto dto,
            IReadOnlyCollection<CheckoutLine> checkoutLines,
            IReadOnlyCollection<CartItem>? cartItemsToRemove)
        {
            var paymentMethod = dto.PaymentMethod?.Trim().ToUpperInvariant();
            if (paymentMethod is not ("COD" or "VNPAY"))
            {
                return new CheckoutResponseDto { Success = false, Message = "Phương thức thanh toán không hợp lệ." };
            }

            if (paymentMethod == "VNPAY")
            {
                return await CreateVnpayCheckoutSessionAsync(
                    userId,
                    dto,
                    checkoutLines,
                    cartItemsToRemove == null ? BuyNowCheckoutMode : CartCheckoutMode);
            }

            return await CreateOrderAsync(userId, dto, checkoutLines, cartItemsToRemove, null);
        }

        private async Task<CheckoutResponseDto> CreateVnpayCheckoutSessionAsync(
            Guid? userId,
            CheckoutRequestDto dto,
            IReadOnlyCollection<CheckoutLine> checkoutLines,
            string checkoutMode)
        {
            if (string.IsNullOrWhiteSpace(_configuration["Vnpay:TmnCode"]) ||
                string.IsNullOrWhiteSpace(_configuration["Vnpay:HashSecret"]) ||
                string.IsNullOrWhiteSpace(_configuration["Vnpay:BaseUrl"]) ||
                string.IsNullOrWhiteSpace(_configuration["Vnpay:CallbackUrl"]))
            {
                return new CheckoutResponseDto
                {
                    Success = false,
                    Message = "Chưa cấu hình VNPay. Vui lòng kiểm tra Vnpay:TmnCode, HashSecret, BaseUrl và CallbackUrl trong appsettings.json."
                };
            }

            foreach (var line in checkoutLines)
            {
                if (line.ProductDetail.Quantity < line.Quantity)
                {
                    return new CheckoutResponseDto
                    {
                        Success = false,
                        Message = $"Sản phẩm '{line.ProductDetail.Product?.Product_Name}' không đủ số lượng."
                    };
                }
            }

            try
            {
                await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                var subtotal = checkoutLines.Sum(line => line.UnitPrice * line.Quantity);
                var voucher = await GetVoucherApplicationAsync(userId, dto.VoucherCode, subtotal);
                if (!voucher.Success)
                {
                    return new CheckoutResponseDto { Success = false, Message = voucher.Message };
                }

                var totalprice = Math.Max(0, subtotal - voucher.DiscountAmount) + dto.ShippingFee;
                var vnPayService = _serviceProvider.GetRequiredService<IVnPayService>();
                var paymentUrl = vnPayService.CreatePaymentUrl(totalprice);

                if (paymentUrl.PaymentId <= 0)
                {
                    return new CheckoutResponseDto
                    {
                        Success = false,
                        Message = "VNPay không tạo được mã phiên thanh toán hợp lệ."
                    };
                }

                var transactionDate = GetPaymentUrlValue(paymentUrl.Url, "vnp_CreateDate");
                if (string.IsNullOrWhiteSpace(transactionDate))
                {
                    return new CheckoutResponseDto
                    {
                        Success = false,
                        Message = "VNPay không trả về thời điểm khởi tạo giao dịch hợp lệ."
                    };
                }

                var pendingLines = checkoutLines.Select(line => new VnpayCheckoutLine
                {
                    ProductDetailId = line.ProductDetail.ProductDetail_Id,
                    Quantity = line.Quantity,
                    UnitPrice = line.UnitPrice
                }).ToList();

                var session = new VnpayCheckoutSession
                {
                    PaymentId = paymentUrl.PaymentId,
                    TransactionDate = transactionDate,
                    User_Id = userId,
                    CheckoutMode = checkoutMode,
                    Fullname = dto.Fullname,
                    PhoneNumber = dto.PhoneNumber,
                    Email = dto.Email,
                    Address = dto.Address,
                    ProvinceId = dto.ProvinceId,
                    DistrictId = dto.DistrictId,
                    WardCode = dto.WardCode,
                    ShippingFee = dto.ShippingFee,
                    Subtotal = subtotal,
                    Voucher_Id = voucher.VoucherId,
                    VoucherCode = voucher.Code,
                    VoucherDiscount = voucher.DiscountAmount,
                    Note = dto.Note,
                    Totalprice = totalprice,
                    ItemsJson = JsonSerializer.Serialize(pendingLines),
                    CreatedAt = DateTime.UtcNow,
                    ExpiresAt = DateTime.UtcNow.AddMinutes(30)
                };

                _context.VnpayCheckoutSessions.Add(session);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return new CheckoutResponseDto
                {
                    Success = true,
                    PaymentUrl = paymentUrl.Url,
                    Message = "Chuyển hướng đến cổng thanh toán..."
                };
            }
            catch (Exception ex)
            {
                return new CheckoutResponseDto
                {
                    Success = false,
                    Message = $"Không thể khởi tạo thanh toán VNPay: {ex.Message}"
                };
            }
        }

        private async Task<CheckoutResponseDto> CreateOrderAsync(
            Guid? userId,
            CheckoutRequestDto dto,
            IReadOnlyCollection<CheckoutLine> checkoutLines,
            IReadOnlyCollection<CartItem>? cartItemsToRemove,
            string? vnpayTransactionNo)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            try
            {
                var productTotal = checkoutLines.Sum(item => item.UnitPrice * item.Quantity);
                var voucher = await GetVoucherApplicationAsync(userId, dto.VoucherCode, productTotal);
                if (!voucher.Success)
                {
                    await transaction.RollbackAsync();
                    return new CheckoutResponseDto { Success = false, Message = voucher.Message };
                }
                var affectedProductIds = new HashSet<int>();

                foreach (var item in checkoutLines)
                {
                    if (item.ProductDetail.Quantity < item.Quantity)
                    {
                        await transaction.RollbackAsync();
                        return new CheckoutResponseDto
                        {
                            Success = false,
                            Message = $"Sản phẩm '{item.ProductDetail.Product?.Product_Name}' không đủ số lượng."
                        };
                    }

                    item.ProductDetail.Quantity -= item.Quantity;
                    _context.ProductDetails.Update(item.ProductDetail);
                    affectedProductIds.Add(item.ProductDetail.Product_Id);
                }

                var orderDate = DateTime.Now;
                var returnWindowDays = await GetCurrentReturnWindowDaysAsync();
                var warrantyMonths = await GetCurrentWarrantyMonthsAsync();
                var order = new Order
                {
                    User_Id = userId,
                    OrderDate = orderDate,
                    Status = Status.InProgress,
                    ReturnWindowDays = returnWindowDays,
                    WarrantyMonths = warrantyMonths,
                    Fullname = dto.Fullname,
                    PhoneNumber = dto.PhoneNumber,
                    Email = dto.Email,
                    Address = dto.Address,
                    ProvinceId = dto.ProvinceId,
                    DistrictId = dto.DistrictId,
                    WardCode = dto.WardCode,
                    ShippingFee = dto.ShippingFee,
                    Subtotal = productTotal,
                    Voucher_Id = voucher.VoucherId,
                    VoucherCode = voucher.Code,
                    VoucherDiscount = voucher.DiscountAmount,
                    Note = dto.Note,
                    Totalprice = Math.Max(0, productTotal - voucher.DiscountAmount) + dto.ShippingFee,
                    VnpayTxnRef = vnpayTransactionNo
                };

                _context.Orders.Add(order);
                await _context.SaveChangesAsync();

                _context.OrderDetails.AddRange(checkoutLines.Select(item => new OrderDetail
                {
                    Order_Id = order.Order_Id,
                    ProductDetail_Id = item.ProductDetail.ProductDetail_Id,
                    Quantity = item.Quantity,
                    Price = item.UnitPrice
                }));

                AddVoucherUsage(order, userId, voucher);

                if (cartItemsToRemove?.Count > 0)
                {
                    _context.CartItems.RemoveRange(cartItemsToRemove);
                }

                await _context.SaveChangesAsync();

                foreach (var productId in affectedProductIds)
                {
                    await CheckAndUpdateProductStatus(productId);
                }

                await transaction.CommitAsync();
                await SendOrderConfirmationSafelyAsync(order);
                return new CheckoutResponseDto
                {
                    Success = true,
                    OrderId = order.Order_Id,
                    Message = vnpayTransactionNo == null
                        ? $"Đặt hàng thành công! Đơn hàng #{order.Order_Id}. Phí ship: {order.ShippingFee:N0}đ"
                        : "Thanh toán VNPay thành công. Đơn hàng đang chờ admin xác nhận."
                };
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return new CheckoutResponseDto { Success = false, Message = $"Lỗi khi đặt hàng: {ex.Message}" };
            }
        }

        public async Task<VnpayReturnResultDto> ProcessVnpayReturnAsync(HttpRequest request)
        {
            var responseCode = request.Query["vnp_ResponseCode"].ToString();
            var transactionStatus = request.Query["vnp_TransactionStatus"].ToString();
            var paymentId = ParseLong(request.Query["vnp_TxnRef"].FirstOrDefault());
            var transactionNoFromQuery = request.Query["vnp_TransactionNo"].FirstOrDefault();

            var session = paymentId > 0
                ? await _context.VnpayCheckoutSessions.FirstOrDefaultAsync(item => item.PaymentId == paymentId)
                : null;

            if (responseCode != "00" || transactionStatus != "00")
            {
                var checkoutMode = session?.CheckoutMode ?? CartCheckoutMode;
                if (session != null && !session.IsCompleted)
                {
                    _context.VnpayCheckoutSessions.Remove(session);
                    await _context.SaveChangesAsync();
                }

                var wasCancelled = responseCode == "24";
                return new VnpayReturnResultDto
                {
                    Success = false,
                    ReturnToCheckout = true,
                    CheckoutMode = checkoutMode,
                    Message = wasCancelled
                        ? "Bạn đã hủy thanh toán VNPay. Đơn hàng chưa được tạo, tồn kho và giỏ hàng được giữ nguyên."
                        : "Thanh toán VNPay không thành công. Đơn hàng chưa được tạo."
                };
            }

            VNPAY.Models.VnpayPaymentResult paymentResult;
            try
            {
                var vnPayService = _serviceProvider.GetRequiredService<IVnPayService>();
                paymentResult = vnPayService.GetPaymentResult(request);
            }
            catch (Exception ex)
            {
                return new VnpayReturnResultDto
                {
                    Success = false,
                    ReturnToCheckout = true,
                    CheckoutMode = session?.CheckoutMode ?? CartCheckoutMode,
                    Message = $"Không thể xác thực kết quả VNPay. Đơn hàng chưa được tạo: {ex.Message}"
                };
            }

            if (paymentResult.PaymentId > 0)
            {
                paymentId = paymentResult.PaymentId;
            }

            if (paymentId <= 0)
            {
                return FailedVnpayReturn(session, "VNPay không trả về mã phiên thanh toán hợp lệ.");
            }

            session = await _context.VnpayCheckoutSessions
                .FirstOrDefaultAsync(item => item.PaymentId == paymentId);

            if (session == null)
            {
                var existingTransactionNo = paymentResult.VnpayTransactionId > 0
                    ? paymentResult.VnpayTransactionId.ToString()
                    : transactionNoFromQuery;
                var existingOrder = string.IsNullOrWhiteSpace(existingTransactionNo)
                    ? null
                    : await _context.Orders.AsNoTracking()
                        .FirstOrDefaultAsync(order => order.VnpayTxnRef == existingTransactionNo);

                return existingOrder == null
                    ? FailedVnpayReturn(null, $"Không tìm thấy phiên thanh toán VNPay {paymentId}.")
                    : new VnpayReturnResultDto
                    {
                        Success = true,
                        Message = "Thanh toán VNPay thành công. Đơn hàng đang chờ admin xác nhận.",
                        OrderId = existingOrder.Order_Id
                    };
            }

            if (session.IsCompleted && session.Order_Id.HasValue)
            {
                return new VnpayReturnResultDto
                {
                    Success = true,
                    Message = "Thanh toán VNPay thành công. Đơn hàng đang chờ admin xác nhận.",
                    OrderId = session.Order_Id
                };
            }

            if (session.ExpiresAt < DateTime.UtcNow)
            {
                _context.VnpayCheckoutSessions.Remove(session);
                await _context.SaveChangesAsync();
                return FailedVnpayReturn(session, "Phiên thanh toán VNPay đã hết hạn. Đơn hàng chưa được tạo.");
            }

            var transactionNo = paymentResult.VnpayTransactionId > 0
                ? paymentResult.VnpayTransactionId.ToString()
                : transactionNoFromQuery;

            if (string.IsNullOrWhiteSpace(transactionNo))
            {
                return FailedVnpayReturn(session, "VNPay không trả về mã giao dịch hợp lệ.");
            }

            if (!IsReturnedAmountValid(request, session.Totalprice))
            {
                return FailedVnpayReturn(session, "Số tiền VNPay trả về không khớp với phiên thanh toán.");
            }

            return await CompleteVnpayCheckoutAsync(session, transactionNo);
        }

        private async Task<VnpayReturnResultDto> CompleteVnpayCheckoutAsync(
            VnpayCheckoutSession session,
            string transactionNo)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            try
            {
                session = await _context.VnpayCheckoutSessions
                    .FirstAsync(item => item.VnpayCheckoutSession_Id == session.VnpayCheckoutSession_Id);

                if (session.IsCompleted && session.Order_Id.HasValue)
                {
                    await transaction.CommitAsync();
                    return new VnpayReturnResultDto
                    {
                        Success = true,
                        Message = "Thanh toán VNPay thành công. Đơn hàng đang chờ admin xác nhận.",
                        OrderId = session.Order_Id
                    };
                }

                var pendingLines = JsonSerializer.Deserialize<List<VnpayCheckoutLine>>(session.ItemsJson) ?? new();
                if (pendingLines.Count == 0)
                {
                    await transaction.RollbackAsync();
                    return FailedVnpayReturn(session, "Phiên thanh toán không có sản phẩm hợp lệ.");
                }

                var detailIds = pendingLines.Select(item => item.ProductDetailId).Distinct().ToList();
                var productDetails = await _context.ProductDetails
                    .Include(detail => detail.Product)
                    .Where(detail => detailIds.Contains(detail.ProductDetail_Id))
                    .ToDictionaryAsync(detail => detail.ProductDetail_Id);

                var checkoutLines = new List<CheckoutLine>();
                foreach (var pendingLine in pendingLines)
                {
                    if (!productDetails.TryGetValue(pendingLine.ProductDetailId, out var productDetail))
                    {
                        await transaction.RollbackAsync();
                        return FailedVnpayReturn(session, "Một sản phẩm trong phiên thanh toán không còn tồn tại.");
                    }

                    if (productDetail.Quantity < pendingLine.Quantity)
                    {
                        await transaction.RollbackAsync();
                        return FailedVnpayReturn(
                            session,
                            $"Sản phẩm '{productDetail.Product?.Product_Name}' không còn đủ tồn kho để hoàn tất đơn đã thanh toán.");
                    }

                    checkoutLines.Add(new CheckoutLine
                    {
                        ProductDetail = productDetail,
                        Quantity = pendingLine.Quantity,
                        UnitPrice = pendingLine.UnitPrice
                    });
                }

                var orderDate = DateTime.Now;
                var returnWindowDays = await GetCurrentReturnWindowDaysAsync();
                var warrantyMonths = await GetCurrentWarrantyMonthsAsync();
                var order = new Order
                {
                    User_Id = session.User_Id,
                    OrderDate = orderDate,
                    Status = Status.InProgress,
                    ReturnWindowDays = returnWindowDays,
                    WarrantyMonths = warrantyMonths,
                    Fullname = session.Fullname,
                    PhoneNumber = session.PhoneNumber,
                    Email = session.Email,
                    Address = session.Address,
                    ProvinceId = session.ProvinceId,
                    DistrictId = session.DistrictId,
                    WardCode = session.WardCode,
                    ShippingFee = session.ShippingFee,
                    Subtotal = session.Subtotal,
                    Voucher_Id = session.Voucher_Id,
                    VoucherCode = session.VoucherCode,
                    VoucherDiscount = session.VoucherDiscount,
                    Note = session.Note,
                    Totalprice = session.Totalprice,
                    VnpayTxnRef = transactionNo
                };

                var affectedProductIds = new HashSet<int>();
                foreach (var line in checkoutLines)
                {
                    line.ProductDetail.Quantity -= line.Quantity;
                    affectedProductIds.Add(line.ProductDetail.Product_Id);
                }

                _context.Orders.Add(order);
                await _context.SaveChangesAsync();

                _context.OrderDetails.AddRange(checkoutLines.Select(line => new OrderDetail
                {
                    Order_Id = order.Order_Id,
                    ProductDetail_Id = line.ProductDetail.ProductDetail_Id,
                    Quantity = line.Quantity,
                    Price = line.UnitPrice
                }));

                if (session.Voucher_Id.HasValue && session.VoucherDiscount > 0)
                {
                    _context.VoucherUsages.Add(new VoucherUsage
                    {
                        Voucher_Id = session.Voucher_Id.Value,
                        Order_Id = order.Order_Id,
                        User_Id = session.User_Id,
                        DiscountAmount = session.VoucherDiscount,
                        UsedAt = DateTime.Now
                    });
                }

                if (session.CheckoutMode == CartCheckoutMode && session.User_Id.HasValue)
                {
                    var purchasedDetailIds = checkoutLines
                        .Select(line => line.ProductDetail.ProductDetail_Id)
                        .ToHashSet();
                    var purchasedCartItems = await _context.CartItems
                        .Where(item =>
                            item.User_Id == session.User_Id.Value &&
                            purchasedDetailIds.Contains(item.ProductDetail_Id))
                        .ToListAsync();

                    if (purchasedCartItems.Count > 0)
                    {
                        _context.CartItems.RemoveRange(purchasedCartItems);
                    }
                }

                session.IsCompleted = true;
                session.CompletedAt = DateTime.UtcNow;
                session.Order_Id = order.Order_Id;
                session.TransactionNo = transactionNo;

                await _context.SaveChangesAsync();

                foreach (var productId in affectedProductIds)
                {
                    await CheckAndUpdateProductStatus(productId);
                }

                await transaction.CommitAsync();
                await SendOrderConfirmationSafelyAsync(order);
                return new VnpayReturnResultDto
                {
                    Success = true,
                    Message = "Thanh toán VNPay thành công. Đơn hàng đang chờ admin xác nhận.",
                    OrderId = order.Order_Id
                };
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return FailedVnpayReturn(
                    session,
                    $"Thanh toán đã được VNPay xác nhận nhưng hệ thống chưa thể tạo đơn: {ex.Message}",
                    returnToCheckout: false);
            }
        }

        private async Task CheckAndUpdateProductStatus(int productId)
        {
            var details = await _context.ProductDetails
                .Where(pd => pd.Product_Id == productId)
                .AsNoTracking()
                .ToListAsync();
            var product = await _context.Products.FindAsync(productId);
            if (product == null) return;

            var hasStock = details.Any(pd => pd.Quantity > 0);
            if (!hasStock && product.Status == StatusProduct.Selling)
            {
                product.Status = StatusProduct.OutOfStock;
                _context.Products.Update(product);
                await _context.SaveChangesAsync();
            }
            else if (hasStock && product.Status == StatusProduct.OutOfStock)
            {
                product.Status = StatusProduct.Selling;
                _context.Products.Update(product);
                await _context.SaveChangesAsync();
            }
        }

        private async Task SendOrderConfirmationSafelyAsync(Order order)
        {
            if (_emailService == null || string.IsNullOrWhiteSpace(order.Email))
                return;

            try
            {
                var items = await _context.OrderDetails
                    .AsNoTracking()
                    .Where(detail => detail.Order_Id == order.Order_Id)
                    .Include(detail => detail.ProductDetails)!
                        .ThenInclude(detail => detail!.Product)
                    .Include(detail => detail.ProductDetails)!
                        .ThenInclude(detail => detail!.Size)
                    .Include(detail => detail.ProductDetails)!
                        .ThenInclude(detail => detail!.Variant)
                    .Select(detail => new OrderConfirmationItemDto
                    {
                        ProductName = detail.ProductDetails!.Product!.Product_Name,
                        SizeName = detail.ProductDetails.Size != null
                            ? detail.ProductDetails.Size.Size_Name ?? string.Empty
                            : string.Empty,
                        VariantName = detail.ProductDetails.Variant != null
                            ? detail.ProductDetails.Variant.Variants_Name ?? string.Empty
                            : string.Empty,
                        Quantity = detail.Quantity,
                        UnitPrice = detail.Price
                    })
                    .ToListAsync();

                var paidByVnpay = !string.IsNullOrWhiteSpace(order.VnpayTxnRef);
                await _emailService.SendOrderConfirmationAsync(new OrderConfirmationEmailDto
                {
                    RecipientEmail = order.Email,
                    RecipientName = order.Fullname ?? "Khách hàng",
                    OrderId = order.Order_Id,
                    OrderDate = order.OrderDate,
                    ReturnWindowDays = order.ReturnWindowDays,
                    WarrantyMonths = order.WarrantyMonths,
                    WarrantyExpiresAt = order.OrderDate.AddMonths(order.WarrantyMonths),
                    Address = order.Address ?? string.Empty,
                    PhoneNumber = order.PhoneNumber ?? string.Empty,
                    PaymentMethod = paidByVnpay ? "VNPay" : "Thanh toán khi nhận hàng (COD)",
                    PaymentStatus = paidByVnpay ? "Đã thanh toán" : "Chưa thanh toán",
                    ShippingFee = order.ShippingFee,
                    VoucherCode = order.VoucherCode,
                    VoucherDiscount = order.VoucherDiscount,
                    TotalPrice = order.Totalprice,
                    Items = items
                });
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Không thể gửi email xác nhận đơn hàng {OrderId}", order.Order_Id);
            }
        }

        private static VnpayReturnResultDto FailedVnpayReturn(
            VnpayCheckoutSession? session,
            string message,
            bool returnToCheckout = true)
        {
            return new VnpayReturnResultDto
            {
                Success = false,
                ReturnToCheckout = returnToCheckout,
                CheckoutMode = session?.CheckoutMode ?? CartCheckoutMode,
                Message = message
            };
        }

        private static string? GetPaymentUrlValue(string paymentUrl, string key)
        {
            if (!Uri.TryCreate(paymentUrl, UriKind.Absolute, out var uri)) return null;
            var query = QueryHelpers.ParseQuery(uri.Query);
            return query.TryGetValue(key, out var value) ? value.FirstOrDefault() : null;
        }

        private async Task<int> GetCurrentWarrantyMonthsAsync()
        {
            return await _context.WarrantyPolicies
                .AsNoTracking()
                .Where(policy => policy.WarrantyPolicy_Id == 1)
                .Select(policy => (int?)policy.WarrantyMonths)
                .FirstOrDefaultAsync() ?? 6;
        }

        private async Task<int> GetCurrentReturnWindowDaysAsync()
        {
            return await _context.ReturnPolicies
                .AsNoTracking()
                .Where(policy => policy.ReturnPolicy_Id == 1)
                .Select(policy => (int?)policy.ReturnWindowDays)
                .FirstOrDefaultAsync() ?? 5;
        }

        private static long ParseLong(string? value)
        {
            return long.TryParse(value, out var result) ? result : 0;
        }

        private static bool IsReturnedAmountValid(HttpRequest request, decimal expectedAmount)
        {
            var rawAmount = request.Query["vnp_Amount"].FirstOrDefault();
            if (string.IsNullOrWhiteSpace(rawAmount)) return true;

            return decimal.TryParse(rawAmount, out var returnedAmount) &&
                   returnedAmount / 100m == expectedAmount;
        }

        private async Task<VoucherApplicationResult> GetVoucherApplicationAsync(
            Guid? userId,
            string? voucherCode,
            decimal subtotal)
        {
            if (string.IsNullOrWhiteSpace(voucherCode))
            {
                return new VoucherApplicationResult { Success = true };
            }

            if (_voucherService == null)
            {
                return new VoucherApplicationResult
                {
                    Success = false,
                    Message = "Dịch vụ voucher chưa được cấu hình."
                };
            }

            return await _voucherService.ValidateForOrderAsync(userId, voucherCode, subtotal);
        }

        private void AddVoucherUsage(
            Order order,
            Guid? userId,
            VoucherApplicationResult voucher)
        {
            if (!voucher.VoucherId.HasValue || voucher.DiscountAmount <= 0) return;

            _context.VoucherUsages.Add(new VoucherUsage
            {
                Voucher_Id = voucher.VoucherId.Value,
                Order_Id = order.Order_Id,
                User_Id = userId,
                DiscountAmount = voucher.DiscountAmount,
                UsedAt = DateTime.Now
            });
        }

        private sealed class CheckoutLine
        {
            public ProductDetail ProductDetail { get; init; } = null!;
            public int Quantity { get; init; }
            public decimal UnitPrice { get; init; }
        }

        private sealed class VnpayCheckoutLine
        {
            public int ProductDetailId { get; set; }
            public int Quantity { get; set; }
            public decimal UnitPrice { get; set; }
        }
    }
}
