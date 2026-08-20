using BEShoe.Data;
using BEShoe.DTO;
using BEShoe.Enums;
using BEShoe.Interfaces;
using BEShoe.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace BEShoe.Services
{
    public class ReturnService : IReturnService
    {
        private const int CurrentPolicyId = 1;
        private const int DefaultReturnWindowDays = 5;
        private const int MaxEvidenceImages = 5;
        private const long MaxImageSize = 5 * 1024 * 1024;
        private static readonly string[] AllowedImageExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
        private readonly ApplicationDbContext _context;
        private readonly string _storageRoot = "wwwroot/assets/returns";

        public ReturnService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<ReturnPolicyResponseDto> GetPolicyAsync()
        {
            var policy = await _context.ReturnPolicies
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.ReturnPolicy_Id == CurrentPolicyId);

            return new ReturnPolicyResponseDto
            {
                ReturnWindowDays = policy?.ReturnWindowDays ?? DefaultReturnWindowDays,
                UpdatedAt = policy?.UpdatedAt ?? DateTime.MinValue
            };
        }

        public async Task<(bool Success, string Message, ReturnPolicyResponseDto? Data)> UpdatePolicyAsync(UpdateReturnPolicyDto dto)
        {
            if (dto.ReturnWindowDays is < 1 or > 365)
                return (false, "Thời hạn trả hàng phải từ 1 đến 365 ngày.", null);

            var policy = await _context.ReturnPolicies
                .FirstOrDefaultAsync(item => item.ReturnPolicy_Id == CurrentPolicyId);

            if (policy == null)
            {
                policy = new ReturnPolicy { ReturnPolicy_Id = CurrentPolicyId };
                _context.ReturnPolicies.Add(policy);
            }

            policy.ReturnWindowDays = dto.ReturnWindowDays;
            policy.UpdatedAt = DateTime.Now;
            await _context.SaveChangesAsync();

            return (true, $"Đã thiết lập thời hạn trả hàng {policy.ReturnWindowDays} ngày.", new ReturnPolicyResponseDto
            {
                ReturnWindowDays = policy.ReturnWindowDays,
                UpdatedAt = policy.UpdatedAt
            });
        }

        public async Task<(bool Success, string Message, ReturnEligibilityResponseDto? Data)> GetEligibilityAsync(long orderId, Guid userId)
        {
            var order = await _context.Orders
                .AsNoTracking()
                .Include(item => item.OrderDetails!)
                    .ThenInclude(item => item.ProductDetails!)
                        .ThenInclude(item => item.Product)
                .Include(item => item.OrderDetails!)
                    .ThenInclude(item => item.ProductDetails!)
                        .ThenInclude(item => item.Size)
                .Include(item => item.OrderDetails!)
                    .ThenInclude(item => item.ProductDetails!)
                        .ThenInclude(item => item.Variant)
                .FirstOrDefaultAsync(item => item.Order_Id == orderId && item.User_Id == userId);

            if (order == null) return (false, "Không tìm thấy đơn hàng thuộc tài khoản này.", null);

            var orderDetails = order.OrderDetails ?? new List<OrderDetail>();
            var orderDetailIds = orderDetails.Select(item => item.OrderDetail_Id).ToList();
            var returnQuantities = await GetUnavailableReturnQuantitiesAsync(orderDetailIds);
            var warrantyQuantities = await GetActiveWarrantyQuantitiesAsync(orderDetailIds);
            var deliveredAt = order.DeliveredAt ?? order.OrderDate;
            var orderIsCompleted = order.Status == Status.Success;
            var returnWindowDays = order.ReturnWindowDays is >= 1 and <= 365
                ? order.ReturnWindowDays
                : DefaultReturnWindowDays;

            var response = new ReturnEligibilityResponseDto
            {
                Order_Id = order.Order_Id,
                OrderStatus = order.Status.ToString(),
                DeliveredAt = order.DeliveredAt,
                GeneralReason = orderIsCompleted ? null : "Chỉ đơn hàng đã giao thành công mới được yêu cầu trả hàng."
            };

            foreach (var detail in orderDetails)
            {
                var product = detail.ProductDetails?.Product;
                var deadline = deliveredAt.AddDays(returnWindowDays);
                var unavailable = returnQuantities.GetValueOrDefault(detail.OrderDetail_Id)
                    + warrantyQuantities.GetValueOrDefault(detail.OrderDetail_Id);
                var eligibleQuantity = Math.Max(0, detail.Quantity - unavailable);
                string? reason = null;

                if (!orderIsCompleted) reason = response.GeneralReason;
                else if (returnWindowDays <= 0) reason = "Sản phẩm này không áp dụng trả hàng.";
                else if (DateTime.Now > deadline) reason = $"Đã quá hạn trả hàng ngày {deadline:dd/MM/yyyy}.";
                else if (eligibleQuantity <= 0) reason = "Toàn bộ số lượng đã được trả hoặc đang nằm trong yêu cầu hậu mãi khác.";

                response.Items.Add(new ReturnEligibilityItemDto
                {
                    OrderDetail_Id = detail.OrderDetail_Id,
                    ProductDetail_Id = detail.ProductDetail_Id,
                    ProductName = product?.Product_Name ?? "Sản phẩm không xác định",
                    ImageUrl = product?.ImageUrl,
                    SizeName = detail.ProductDetails?.Size?.Size_Name,
                    VariantName = detail.ProductDetails?.Variant?.Variants_Name,
                    PurchasedQuantity = detail.Quantity,
                    UnavailableQuantity = unavailable,
                    EligibleQuantity = eligibleQuantity,
                    IsEligible = reason == null,
                    IneligibleReason = reason,
                    ReturnDeadline = deadline
                });
            }

            response.CanCreateRequest = response.Items.Any(item => item.IsEligible);
            return (true, "Thành công.", response);
        }

        public async Task<(bool Success, string Message, long? RequestId)> CreateAsync(CreateReturnRequestDto dto, Guid userId)
        {
            if (dto.Items == null || dto.Items.Count == 0)
                return (false, "Vui lòng chọn ít nhất một sản phẩm cần trả.", null);

            if (dto.Items.GroupBy(item => item.OrderDetail_Id).Any(group => group.Count() > 1))
                return (false, "Danh sách có chi tiết đơn hàng bị trùng.", null);

            var fileValidation = ValidateImages(dto.EvidenceImages);
            if (fileValidation != null) return (false, fileValidation, null);

            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var eligibilityResult = await GetEligibilityAsync(dto.Order_Id, userId);
            if (!eligibilityResult.Success || eligibilityResult.Data == null)
                return (false, eligibilityResult.Message, null);

            var eligibilityById = eligibilityResult.Data.Items.ToDictionary(item => item.OrderDetail_Id);
            foreach (var selectedItem in dto.Items)
            {
                if (!eligibilityById.TryGetValue(selectedItem.OrderDetail_Id, out var eligibility))
                    return (false, $"Chi tiết đơn hàng #{selectedItem.OrderDetail_Id} không thuộc đơn hàng này.", null);
                if (!eligibility.IsEligible)
                    return (false, $"{eligibility.ProductName}: {eligibility.IneligibleReason}", null);
                if (selectedItem.Quantity > eligibility.EligibleQuantity)
                    return (false, $"{eligibility.ProductName}: chỉ còn {eligibility.EligibleQuantity} sản phẩm có thể trả.", null);
            }

            var order = await _context.Orders
                .Include(item => item.OrderDetails)
                .FirstAsync(item => item.Order_Id == dto.Order_Id && item.User_Id == userId);
            var detailsById = order.OrderDetails!.ToDictionary(item => item.OrderDetail_Id);
            var voucherRatio = order.Subtotal > 0
                ? Math.Clamp(order.VoucherDiscount / order.Subtotal, 0, 1)
                : 0;
            var savedFiles = new List<string>();

            try
            {
                var request = new ReturnRequest
                {
                    Order_Id = dto.Order_Id,
                    User_Id = userId,
                    Reason = dto.Reason.Trim(),
                    CustomerNote = dto.CustomerNote?.Trim(),
                    RequestedAt = DateTime.Now,
                    Status = ReturnStatus.Requested
                };

                foreach (var selectedItem in dto.Items)
                {
                    var orderDetail = detailsById[selectedItem.OrderDetail_Id];
                    var estimatedRefund = decimal.Round(
                        orderDetail.Price * selectedItem.Quantity * (1 - voucherRatio),
                        0,
                        MidpointRounding.AwayFromZero);

                    request.Items.Add(new ReturnRequestItem
                    {
                        OrderDetail_Id = selectedItem.OrderDetail_Id,
                        RequestedQuantity = selectedItem.Quantity,
                        RefundAmount = estimatedRefund,
                        Status = ReturnStatus.Requested
                    });
                    request.RefundAmount += estimatedRefund;
                }

                _context.ReturnRequests.Add(request);
                await _context.SaveChangesAsync();

                foreach (var file in dto.EvidenceImages ?? new List<IFormFile>())
                {
                    var storedFile = await SaveImageAsync(request.ReturnRequest_Id, file);
                    savedFiles.Add(storedFile.FullPath);
                    request.Images.Add(new ReturnRequestImage { ImagePath = storedFile.FileName });
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
                return (true, "Đã gửi yêu cầu trả hàng. Cửa hàng sẽ kiểm tra và phản hồi.", request.ReturnRequest_Id);
            }
            catch
            {
                await transaction.RollbackAsync();
                DeleteFiles(savedFiles);
                return (false, "Không thể tạo yêu cầu trả hàng. Vui lòng thử lại.", null);
            }
        }

        public async Task<IEnumerable<ReturnRequestListResponseDto>> GetUserRequestsAsync(Guid userId)
        {
            var requests = await GetListQuery()
                .Where(request => request.User_Id == userId)
                .OrderByDescending(request => request.RequestedAt)
                .ToListAsync();
            return requests.Select(MapList);
        }

        public async Task<IEnumerable<ReturnRequestListResponseDto>> GetAdminRequestsAsync(ReturnStatus? status)
        {
            var query = GetListQuery();
            if (status.HasValue) query = query.Where(request => request.Status == status.Value);
            var requests = await query.OrderByDescending(request => request.RequestedAt).ToListAsync();
            return requests.Select(MapList);
        }

        public async Task<(bool Success, string Message, ReturnRequestDetailResponseDto? Data)> GetDetailAsync(long requestId, Guid? userId = null)
        {
            var query = DetailQuery();
            if (userId.HasValue) query = query.Where(request => request.User_Id == userId.Value);
            var request = await query.FirstOrDefaultAsync(item => item.ReturnRequest_Id == requestId);
            return request == null
                ? (false, "Không tìm thấy yêu cầu trả hàng.", null)
                : (true, "Thành công.", MapDetail(request));
        }

        public async Task<(bool Success, string Message)> CancelAsync(long requestId, Guid userId)
        {
            var request = await _context.ReturnRequests
                .Include(item => item.Items)
                .FirstOrDefaultAsync(item => item.ReturnRequest_Id == requestId && item.User_Id == userId);
            if (request == null) return (false, "Không tìm thấy yêu cầu trả hàng.");
            if (request.Status != ReturnStatus.Requested)
                return (false, "Chỉ yêu cầu đang chờ tiếp nhận mới có thể hủy.");

            request.Status = ReturnStatus.Canceled;
            foreach (var item in request.Items) item.Status = ReturnStatus.Canceled;
            await _context.SaveChangesAsync();
            return (true, "Đã hủy yêu cầu trả hàng.");
        }

        public async Task<(bool Success, string Message)> ReviewAsync(long requestId, ReviewReturnRequestDto dto)
        {
            var request = await _context.ReturnRequests
                .Include(item => item.Items)
                .FirstOrDefaultAsync(item => item.ReturnRequest_Id == requestId);
            if (request == null) return (false, "Không tìm thấy yêu cầu trả hàng.");
            if (request.Status != ReturnStatus.Requested)
                return (false, "Yêu cầu này đã được đánh giá trước đó.");
            if (dto.Items == null || dto.Items.Count != request.Items.Count || dto.Items.Select(item => item.ReturnRequestItem_Id).Distinct().Count() != request.Items.Count)
                return (false, "Cần đánh giá đầy đủ từng sản phẩm trong yêu cầu.");

            var decisions = dto.Items.ToDictionary(item => item.ReturnRequestItem_Id);
            foreach (var item in request.Items)
            {
                if (!decisions.TryGetValue(item.ReturnRequestItem_Id, out var decision))
                    return (false, "Có sản phẩm chưa được đánh giá.");
                if (decision.ApprovedQuantity > item.RequestedQuantity)
                    return (false, "Số lượng duyệt không được vượt quá số lượng khách yêu cầu.");

                var unitRefund = item.RequestedQuantity > 0 ? item.RefundAmount / item.RequestedQuantity : 0;
                item.ApprovedQuantity = decision.ApprovedQuantity;
                item.RefundAmount = decimal.Round(unitRefund * decision.ApprovedQuantity, 0, MidpointRounding.AwayFromZero);
                item.AdminNote = decision.AdminNote?.Trim();
                item.Status = decision.ApprovedQuantity == 0
                    ? ReturnStatus.Rejected
                    : decision.ApprovedQuantity == item.RequestedQuantity
                        ? ReturnStatus.Approved
                        : ReturnStatus.PartiallyApproved;
            }

            var approvedItems = request.Items.Count(item => item.ApprovedQuantity > 0);
            request.Status = approvedItems == 0
                ? ReturnStatus.Rejected
                : approvedItems == request.Items.Count && request.Items.All(item => item.ApprovedQuantity == item.RequestedQuantity)
                    ? ReturnStatus.Approved
                    : ReturnStatus.PartiallyApproved;
            request.RefundAmount = request.Items.Sum(item => item.RefundAmount);
            request.AdminNote = dto.AdminNote?.Trim();
            request.ReviewedAt = DateTime.Now;
            await _context.SaveChangesAsync();
            return (true, request.Status == ReturnStatus.Rejected ? "Đã từ chối yêu cầu trả hàng." : "Đã duyệt yêu cầu trả hàng.");
        }

        public async Task<(bool Success, string Message)> UpdateStatusAsync(long requestId, UpdateReturnStatusDto dto)
        {
            var processingItems = (dto.Items ?? new List<ReturnProcessingItemDto>())
                .GroupBy(item => item.ReturnRequestItem_Id)
                .ToDictionary(group => group.Key, group => group.First());
            var affectedProductIds = new HashSet<int>();
            var replacements = new Dictionary<long, ProductDetail>();

            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            try
            {
                var request = await _context.ReturnRequests
                    .Include(item => item.Items)
                        .ThenInclude(item => item.OrderDetail)
                            .ThenInclude(item => item.ProductDetails)
                    .FirstOrDefaultAsync(item => item.ReturnRequest_Id == requestId);
                if (request == null) return (false, "Không tìm thấy yêu cầu trả hàng.");
                if (!CanChangeStatus(request.Status, dto.NewStatus))
                    return (false, $"Không thể chuyển từ {request.Status} sang {dto.NewStatus}.");

                if (dto.NewStatus == ReturnStatus.Refunded)
                {
                    var refundMethod = dto.RefundMethod?.Trim();
                    if (refundMethod is not "Tiền mặt" and not "Chuyển khoản")
                        return (false, "Phương thức hoàn tiền chỉ được là Tiền mặt hoặc Chuyển khoản.");
                    if (refundMethod == "Chuyển khoản" && string.IsNullOrWhiteSpace(dto.RefundTransactionCode))
                        return (false, "Vui lòng nhập mã giao dịch hoàn tiền.");
                }

                if (dto.NewStatus == ReturnStatus.Replacing)
                {
                    var reservedQuantities = new Dictionary<int, int>();
                    foreach (var item in request.Items.Where(item => item.ApprovedQuantity > 0))
                    {
                        if (!processingItems.TryGetValue(item.ReturnRequestItem_Id, out var decision))
                            return (false, "Vui lòng chọn sản phẩm thay thế cho từng sản phẩm được duyệt.");
                        if (decision.Resolution != ReturnResolution.Replace)
                            return (false, "Trạng thái đang đổi sản phẩm chỉ chấp nhận phương án đổi sản phẩm.");
                        if (!decision.ReplacementProductDetail_Id.HasValue
                            || decision.ReplacementQuantity != item.ApprovedQuantity)
                            return (false, "Số lượng đổi phải bằng số lượng đã duyệt trả.");

                        var replacement = await _context.ProductDetails
                            .FirstOrDefaultAsync(detail => detail.ProductDetail_Id == decision.ReplacementProductDetail_Id.Value);
                        if (replacement == null)
                            return (false, "Cấu hình sản phẩm dùng để đổi không tồn tại.");
                        if (item.OrderDetail.ProductDetails == null
                            || replacement.Product_Id != item.OrderDetail.ProductDetails.Product_Id)
                            return (false, "Sản phẩm thay thế phải là một cấu hình thuộc cùng sản phẩm đã mua.");

                        var reservedQuantity = reservedQuantities.GetValueOrDefault(replacement.ProductDetail_Id);
                        if (replacement.Quantity - reservedQuantity < decision.ReplacementQuantity)
                            return (false, "Cấu hình sản phẩm dùng để đổi không đủ tồn kho.");

                        reservedQuantities[replacement.ProductDetail_Id] = reservedQuantity + decision.ReplacementQuantity;
                        replacements[item.ReturnRequestItem_Id] = replacement;
                    }
                }

                request.Status = dto.NewStatus;
                request.AdminNote = dto.AdminNote?.Trim() ?? request.AdminNote;

                if (dto.NewStatus == ReturnStatus.Received) request.ReceivedAt = DateTime.Now;
                if (dto.NewStatus == ReturnStatus.Refunded)
                {
                    request.RefundMethod = dto.RefundMethod?.Trim();
                    request.RefundTransactionCode = dto.RefundTransactionCode?.Trim();
                    foreach (var item in request.Items.Where(item => item.ApprovedQuantity > 0))
                    {
                        item.Resolution = ReturnResolution.Refund;
                        item.Status = ReturnStatus.Refunded;
                    }
                }
                else if (dto.NewStatus == ReturnStatus.Replacing)
                {
                    request.RefundAmount = 0;
                    request.RefundMethod = null;
                    request.RefundTransactionCode = null;

                    foreach (var item in request.Items.Where(item => item.ApprovedQuantity > 0))
                    {
                        var decision = processingItems[item.ReturnRequestItem_Id];
                        var replacement = replacements[item.ReturnRequestItem_Id];

                        item.Resolution = ReturnResolution.Replace;
                        item.ReplacementProductDetail_Id = decision.ReplacementProductDetail_Id;
                        item.ReplacementQuantity = decision.ReplacementQuantity;
                        item.AdminNote = decision.AdminNote?.Trim() ?? item.AdminNote;
                        item.RefundAmount = 0;
                        item.Status = ReturnStatus.Replacing;

                        if (!item.ReplacementStockDeducted)
                        {
                            replacement.Quantity -= item.ReplacementQuantity;
                            item.ReplacementStockDeducted = true;
                            affectedProductIds.Add(replacement.Product_Id);
                        }
                    }
                }
                else if (dto.NewStatus == ReturnStatus.Rejected)
                {
                    request.RefundAmount = 0;
                    foreach (var item in request.Items.Where(item => item.ApprovedQuantity > 0))
                    {
                        item.Resolution = ReturnResolution.Reject;
                        item.RefundAmount = 0;
                        item.Status = ReturnStatus.Rejected;
                    }
                }

                if (dto.NewStatus == ReturnStatus.Completed)
                {
                    foreach (var item in request.Items.Where(item => item.ApprovedQuantity > 0))
                    {
                        var restockQuantity = processingItems.GetValueOrDefault(item.ReturnRequestItem_Id)?.RestockQuantity ?? item.RestockQuantity;
                        if (restockQuantity > item.ApprovedQuantity)
                            return (false, "Số lượng nhập lại kho không được vượt quá số lượng đã duyệt trả.");

                        item.RestockQuantity = restockQuantity;
                        item.Status = ReturnStatus.Completed;
                        if (!item.StockRestored && restockQuantity > 0 && item.OrderDetail.ProductDetails != null)
                        {
                            item.OrderDetail.ProductDetails.Quantity += restockQuantity;
                            item.StockRestored = true;
                            affectedProductIds.Add(item.OrderDetail.ProductDetails.Product_Id);
                        }
                    }
                    request.CompletedAt = DateTime.Now;
                }
                else if (dto.NewStatus is not ReturnStatus.Refunded and not ReturnStatus.Replacing and not ReturnStatus.Rejected)
                {
                    foreach (var item in request.Items.Where(item => item.ApprovedQuantity > 0)) item.Status = dto.NewStatus;
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                return (false, "Không thể cập nhật trạng thái yêu cầu trả hàng.");
            }

            foreach (var productId in affectedProductIds) await UpdateProductStockStatusAsync(productId);
            return (true, "Đã cập nhật trạng thái yêu cầu trả hàng.");
        }

        private IQueryable<ReturnRequest> GetListQuery() => _context.ReturnRequests.AsNoTracking().Include(request => request.User).Include(request => request.Items);

        private IQueryable<ReturnRequest> DetailQuery() => _context.ReturnRequests
            .AsNoTracking()
            .Include(request => request.User)
            .Include(request => request.Images)
            .Include(request => request.Items).ThenInclude(item => item.OrderDetail).ThenInclude(item => item.ProductDetails!).ThenInclude(item => item.Product)
            .Include(request => request.Items).ThenInclude(item => item.OrderDetail).ThenInclude(item => item.ProductDetails!).ThenInclude(item => item.Size)
            .Include(request => request.Items).ThenInclude(item => item.OrderDetail).ThenInclude(item => item.ProductDetails!).ThenInclude(item => item.Variant)
            .Include(request => request.Items).ThenInclude(item => item.ReplacementProductDetail!).ThenInclude(item => item.Product)
            .Include(request => request.Items).ThenInclude(item => item.ReplacementProductDetail!).ThenInclude(item => item.Size)
            .Include(request => request.Items).ThenInclude(item => item.ReplacementProductDetail!).ThenInclude(item => item.Variant);

        private static ReturnRequestListResponseDto MapList(ReturnRequest request) => new()
        {
            ReturnRequest_Id = request.ReturnRequest_Id,
            Order_Id = request.Order_Id,
            User_Id = request.User_Id,
            CustomerName = request.User.Fullname,
            Email = request.User.Email,
            Status = request.Status.ToString(),
            Reason = request.Reason,
            RequestedAt = request.RequestedAt,
            RefundAmount = request.RefundAmount,
            ItemCount = request.Items.Count
        };

        private static ReturnRequestDetailResponseDto MapDetail(ReturnRequest request)
        {
            var result = new ReturnRequestDetailResponseDto
            {
                ReturnRequest_Id = request.ReturnRequest_Id,
                Order_Id = request.Order_Id,
                User_Id = request.User_Id,
                CustomerName = request.User.Fullname,
                Email = request.User.Email,
                Status = request.Status.ToString(),
                Reason = request.Reason,
                RequestedAt = request.RequestedAt,
                RefundAmount = request.RefundAmount,
                ItemCount = request.Items.Count,
                CustomerNote = request.CustomerNote,
                AdminNote = request.AdminNote,
                ReviewedAt = request.ReviewedAt,
                ReceivedAt = request.ReceivedAt,
                CompletedAt = request.CompletedAt,
                RefundMethod = request.RefundMethod,
                RefundTransactionCode = request.RefundTransactionCode,
                ImageUrls = request.Images.Select(image => $"/assets/returns/{request.ReturnRequest_Id}/{image.ImagePath}").ToList()
            };

            result.Items = request.Items.Select(item => new ReturnRequestItemResponseDto
            {
                ReturnRequestItem_Id = item.ReturnRequestItem_Id,
                OrderDetail_Id = item.OrderDetail_Id,
                ProductDetail_Id = item.OrderDetail.ProductDetail_Id,
                ProductName = item.OrderDetail.ProductDetails?.Product?.Product_Name ?? "Sản phẩm không xác định",
                ImageUrl = item.OrderDetail.ProductDetails?.Product?.ImageUrl,
                SizeName = item.OrderDetail.ProductDetails?.Size?.Size_Name,
                VariantName = item.OrderDetail.ProductDetails?.Variant?.Variants_Name,
                PurchasedQuantity = item.OrderDetail.Quantity,
                RequestedQuantity = item.RequestedQuantity,
                ApprovedQuantity = item.ApprovedQuantity,
                RestockQuantity = item.RestockQuantity,
                RefundAmount = item.RefundAmount,
                Status = item.Status.ToString(),
                Resolution = item.Resolution.ToString(),
                AdminNote = item.AdminNote,
                ReplacementProductDetail_Id = item.ReplacementProductDetail_Id,
                ReplacementQuantity = item.ReplacementQuantity,
                ReplacementProductName = item.ReplacementProductDetail?.Product?.Product_Name,
                ReplacementImageUrl = item.ReplacementProductDetail?.Product?.ImageUrl,
                ReplacementSizeName = item.ReplacementProductDetail?.Size?.Size_Name,
                ReplacementVariantName = item.ReplacementProductDetail?.Variant?.Variants_Name
            }).ToList();
            return result;
        }

        private async Task<Dictionary<int, int>> GetUnavailableReturnQuantitiesAsync(List<int> orderDetailIds)
        {
            return await _context.ReturnRequestItems.AsNoTracking()
                .Where(item => orderDetailIds.Contains(item.OrderDetail_Id)
                    && item.ReturnRequest.Status != ReturnStatus.Rejected
                    && item.ReturnRequest.Status != ReturnStatus.Canceled
                    && item.Status != ReturnStatus.Rejected
                    && item.Status != ReturnStatus.Canceled)
                .GroupBy(item => item.OrderDetail_Id)
                .Select(group => new { OrderDetailId = group.Key, Quantity = group.Sum(item => item.RequestedQuantity) })
                .ToDictionaryAsync(item => item.OrderDetailId, item => item.Quantity);
        }

        private async Task<Dictionary<int, int>> GetActiveWarrantyQuantitiesAsync(List<int> orderDetailIds)
        {
            return await _context.WarrantyRequestItems.AsNoTracking()
                .Where(item => orderDetailIds.Contains(item.OrderDetail_Id)
                    && item.WarrantyRequest.Status != WarrantyStatus.Rejected
                    && item.WarrantyRequest.Status != WarrantyStatus.Canceled
                    && item.WarrantyRequest.Status != WarrantyStatus.Completed
                    && item.Status != WarrantyStatus.Rejected
                    && item.Status != WarrantyStatus.Canceled
                    && item.Status != WarrantyStatus.Completed)
                .GroupBy(item => item.OrderDetail_Id)
                .Select(group => new { OrderDetailId = group.Key, Quantity = group.Sum(item => item.RequestedQuantity) })
                .ToDictionaryAsync(item => item.OrderDetailId, item => item.Quantity);
        }

        private static bool CanChangeStatus(ReturnStatus current, ReturnStatus next) => current switch
        {
            ReturnStatus.Approved or ReturnStatus.PartiallyApproved => next is ReturnStatus.AwaitingReturn or ReturnStatus.Canceled,
            ReturnStatus.AwaitingReturn => next is ReturnStatus.Received or ReturnStatus.Canceled,
            ReturnStatus.Received => next == ReturnStatus.Inspecting,
            ReturnStatus.Inspecting => next is ReturnStatus.Refunded or ReturnStatus.Replacing or ReturnStatus.Rejected,
            ReturnStatus.Refunded => next == ReturnStatus.Completed,
            ReturnStatus.Replacing => next == ReturnStatus.ReturningToCustomer,
            ReturnStatus.ReturningToCustomer => next == ReturnStatus.Completed,
            _ => false
        };

        private static string? ValidateImages(List<IFormFile>? files)
        {
            if (files == null) return null;
            if (files.Count > MaxEvidenceImages) return $"Chỉ được tải tối đa {MaxEvidenceImages} ảnh bằng chứng.";
            foreach (var file in files)
            {
                var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (file.Length <= 0 || file.Length > MaxImageSize || !AllowedImageExtensions.Contains(extension) || !file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
                    return "Ảnh bằng chứng phải là JPG, PNG hoặc WEBP và không vượt quá 5 MB mỗi ảnh.";
            }
            return null;
        }

        private async Task<(string FileName, string FullPath)> SaveImageAsync(long requestId, IFormFile file)
        {
            var folder = Path.Combine(Directory.GetCurrentDirectory(), _storageRoot, requestId.ToString());
            Directory.CreateDirectory(folder);
            var fileName = $"{Guid.NewGuid():N}{Path.GetExtension(file.FileName).ToLowerInvariant()}";
            var fullPath = Path.Combine(folder, fileName);
            await using var stream = new FileStream(fullPath, FileMode.CreateNew);
            await file.CopyToAsync(stream);
            return (fileName, fullPath);
        }

        private static void DeleteFiles(IEnumerable<string> paths)
        {
            foreach (var path in paths)
                if (File.Exists(path)) File.Delete(path);
        }

        private async Task UpdateProductStockStatusAsync(int productId)
        {
            var product = await _context.Products.Include(item => item.ProductDetails).FirstOrDefaultAsync(item => item.Product_Id == productId);
            if (product == null) return;
            var hasStock = product.ProductDetails?.Any(item => item.Quantity > 0) == true;
            if (hasStock && product.Status == StatusProduct.OutOfStock) product.Status = StatusProduct.Selling;
            else if (!hasStock && product.Status == StatusProduct.Selling) product.Status = StatusProduct.OutOfStock;
            await _context.SaveChangesAsync();
        }
    }
}
