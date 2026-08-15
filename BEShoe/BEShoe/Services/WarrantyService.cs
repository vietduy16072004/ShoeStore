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
    public class WarrantyService : IWarrantyService
    {
        private const int CurrentPolicyId = 1;
        private const int DefaultWarrantyMonths = 6;
        private const int MaxEvidenceImages = 5;
        private const long MaxImageSize = 5 * 1024 * 1024;
        private static readonly string[] AllowedImageExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
        private readonly ApplicationDbContext _context;
        private readonly string _storageRoot = "wwwroot/assets/warranties";

        public WarrantyService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<WarrantyPolicyResponseDto> GetPolicyAsync()
        {
            var policy = await _context.WarrantyPolicies
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.WarrantyPolicy_Id == CurrentPolicyId);

            return new WarrantyPolicyResponseDto
            {
                WarrantyMonths = policy?.WarrantyMonths ?? DefaultWarrantyMonths,
                UpdatedAt = policy?.UpdatedAt ?? DateTime.MinValue
            };
        }

        public async Task<(bool Success, string Message, WarrantyPolicyResponseDto? Data)> UpdatePolicyAsync(UpdateWarrantyPolicyDto dto)
        {
            if (dto.WarrantyMonths is < 1 or > 12)
                return (false, "Thời hạn bảo hành phải từ 1 đến 12 tháng.", null);

            var policy = await _context.WarrantyPolicies
                .FirstOrDefaultAsync(item => item.WarrantyPolicy_Id == CurrentPolicyId);

            if (policy == null)
            {
                policy = new WarrantyPolicy { WarrantyPolicy_Id = CurrentPolicyId };
                _context.WarrantyPolicies.Add(policy);
            }

            policy.WarrantyMonths = dto.WarrantyMonths;
            policy.UpdatedAt = DateTime.Now;
            await _context.SaveChangesAsync();

            return (true, $"Đã thiết lập thời hạn bảo hành {policy.WarrantyMonths} tháng cho các đơn hàng mới.", new WarrantyPolicyResponseDto
            {
                WarrantyMonths = policy.WarrantyMonths,
                UpdatedAt = policy.UpdatedAt
            });
        }

        public async Task<(bool Success, string Message, WarrantyEligibilityResponseDto? Data)> GetEligibilityAsync(long orderId, Guid userId)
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
            var orderIsCompleted = order.Status == Status.Success;
            var warrantyMonths = order.WarrantyMonths is >= 1 and <= 12
                ? order.WarrantyMonths
                : DefaultWarrantyMonths;
            var deadline = order.OrderDate.AddMonths(warrantyMonths);

            var response = new WarrantyEligibilityResponseDto
            {
                Order_Id = order.Order_Id,
                OrderStatus = order.Status.ToString(),
                DeliveredAt = order.DeliveredAt,
                GeneralReason = orderIsCompleted ? null : "Chỉ đơn hàng đã giao thành công mới được yêu cầu bảo hành."
            };

            foreach (var detail in orderDetails)
            {
                var product = detail.ProductDetails?.Product;
                var unavailable = returnQuantities.GetValueOrDefault(detail.OrderDetail_Id)
                    + warrantyQuantities.GetValueOrDefault(detail.OrderDetail_Id);
                var eligibleQuantity = Math.Max(0, detail.Quantity - unavailable);
                string? reason = null;

                if (!orderIsCompleted) reason = response.GeneralReason;
                else if (DateTime.Now > deadline) reason = $"Đã hết hạn bảo hành ngày {deadline:dd/MM/yyyy}.";
                else if (eligibleQuantity <= 0) reason = "Toàn bộ số lượng đã được trả hoặc đang nằm trong yêu cầu hậu mãi khác.";

                response.Items.Add(new WarrantyEligibilityItemDto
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
                    WarrantyDeadline = deadline
                });
            }

            response.CanCreateRequest = response.Items.Any(item => item.IsEligible);
            return (true, "Thành công.", response);
        }

        public async Task<(bool Success, string Message, long? RequestId)> CreateAsync(CreateWarrantyRequestDto dto, Guid userId)
        {
            if (dto.Items == null || dto.Items.Count == 0)
                return (false, "Vui lòng chọn ít nhất một sản phẩm cần bảo hành.", null);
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
                    return (false, $"{eligibility.ProductName}: chỉ còn {eligibility.EligibleQuantity} sản phẩm có thể bảo hành.", null);
            }

            var savedFiles = new List<string>();
            try
            {
                var request = new WarrantyRequest
                {
                    Order_Id = dto.Order_Id,
                    User_Id = userId,
                    Reason = dto.Reason.Trim(),
                    CustomerNote = dto.CustomerNote?.Trim(),
                    RequestedAt = DateTime.Now,
                    Status = WarrantyStatus.Requested
                };

                foreach (var selectedItem in dto.Items)
                {
                    request.Items.Add(new WarrantyRequestItem
                    {
                        OrderDetail_Id = selectedItem.OrderDetail_Id,
                        RequestedQuantity = selectedItem.Quantity,
                        Status = WarrantyStatus.Requested
                    });
                }

                _context.WarrantyRequests.Add(request);
                await _context.SaveChangesAsync();

                foreach (var file in dto.EvidenceImages ?? new List<IFormFile>())
                {
                    var storedFile = await SaveImageAsync(request.WarrantyRequest_Id, file);
                    savedFiles.Add(storedFile.FullPath);
                    request.Images.Add(new WarrantyRequestImage { ImagePath = storedFile.FileName });
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
                return (true, "Đã gửi yêu cầu bảo hành. Cửa hàng sẽ kiểm tra và phản hồi.", request.WarrantyRequest_Id);
            }
            catch
            {
                await transaction.RollbackAsync();
                DeleteFiles(savedFiles);
                return (false, "Không thể tạo yêu cầu bảo hành. Vui lòng thử lại.", null);
            }
        }

        public async Task<IEnumerable<WarrantyRequestListResponseDto>> GetUserRequestsAsync(Guid userId)
        {
            var requests = await GetListQuery()
                .Where(request => request.User_Id == userId)
                .OrderByDescending(request => request.RequestedAt)
                .ToListAsync();
            return requests.Select(MapList);
        }

        public async Task<IEnumerable<WarrantyRequestListResponseDto>> GetAdminRequestsAsync(WarrantyStatus? status)
        {
            var query = GetListQuery();
            if (status.HasValue) query = query.Where(request => request.Status == status.Value);
            var requests = await query.OrderByDescending(request => request.RequestedAt).ToListAsync();
            return requests.Select(MapList);
        }

        public async Task<(bool Success, string Message, WarrantyRequestDetailResponseDto? Data)> GetDetailAsync(long requestId, Guid? userId = null)
        {
            var query = DetailQuery();
            if (userId.HasValue) query = query.Where(request => request.User_Id == userId.Value);
            var request = await query.FirstOrDefaultAsync(item => item.WarrantyRequest_Id == requestId);
            return request == null
                ? (false, "Không tìm thấy yêu cầu bảo hành.", null)
                : (true, "Thành công.", MapDetail(request));
        }

        public async Task<(bool Success, string Message)> CancelAsync(long requestId, Guid userId)
        {
            var request = await _context.WarrantyRequests
                .Include(item => item.Items)
                .FirstOrDefaultAsync(item => item.WarrantyRequest_Id == requestId && item.User_Id == userId);
            if (request == null) return (false, "Không tìm thấy yêu cầu bảo hành.");
            if (request.Status != WarrantyStatus.Requested)
                return (false, "Chỉ yêu cầu đang chờ tiếp nhận mới có thể hủy.");

            request.Status = WarrantyStatus.Canceled;
            foreach (var item in request.Items) item.Status = WarrantyStatus.Canceled;
            await _context.SaveChangesAsync();
            return (true, "Đã hủy yêu cầu bảo hành.");
        }

        public async Task<(bool Success, string Message)> ReviewAsync(long requestId, ReviewWarrantyRequestDto dto)
        {
            var request = await _context.WarrantyRequests
                .Include(item => item.Items)
                .FirstOrDefaultAsync(item => item.WarrantyRequest_Id == requestId);
            if (request == null) return (false, "Không tìm thấy yêu cầu bảo hành.");
            if (request.Status != WarrantyStatus.Requested)
                return (false, "Yêu cầu này đã được đánh giá trước đó.");
            if (dto.Items == null || dto.Items.Count != request.Items.Count || dto.Items.Select(item => item.WarrantyRequestItem_Id).Distinct().Count() != request.Items.Count)
                return (false, "Cần đánh giá đầy đủ từng sản phẩm trong yêu cầu.");

            var decisions = dto.Items.ToDictionary(item => item.WarrantyRequestItem_Id);
            foreach (var item in request.Items)
            {
                if (!decisions.TryGetValue(item.WarrantyRequestItem_Id, out var decision))
                    return (false, "Có sản phẩm chưa được đánh giá.");
                if (decision.ApprovedQuantity > item.RequestedQuantity)
                    return (false, "Số lượng duyệt không được vượt quá số lượng khách yêu cầu.");

                item.ApprovedQuantity = decision.ApprovedQuantity;
                item.AdminNote = decision.AdminNote?.Trim();
                item.Status = decision.ApprovedQuantity == 0
                    ? WarrantyStatus.Rejected
                    : decision.ApprovedQuantity == item.RequestedQuantity
                        ? WarrantyStatus.Approved
                        : WarrantyStatus.PartiallyApproved;
                if (decision.ApprovedQuantity == 0) item.Resolution = WarrantyResolution.Reject;
            }

            var approvedItems = request.Items.Count(item => item.ApprovedQuantity > 0);
            request.Status = approvedItems == 0
                ? WarrantyStatus.Rejected
                : approvedItems == request.Items.Count && request.Items.All(item => item.ApprovedQuantity == item.RequestedQuantity)
                    ? WarrantyStatus.Approved
                    : WarrantyStatus.PartiallyApproved;
            request.AdminNote = dto.AdminNote?.Trim();
            request.ReviewedAt = DateTime.Now;
            await _context.SaveChangesAsync();
            return (true, request.Status == WarrantyStatus.Rejected ? "Đã từ chối yêu cầu bảo hành." : "Đã duyệt yêu cầu bảo hành.");
        }

        public async Task<(bool Success, string Message)> UpdateStatusAsync(long requestId, UpdateWarrantyStatusDto dto)
        {
            var request = await _context.WarrantyRequests
                .Include(item => item.Items)
                    .ThenInclude(item => item.OrderDetail)
                .FirstOrDefaultAsync(item => item.WarrantyRequest_Id == requestId);
            if (request == null) return (false, "Không tìm thấy yêu cầu bảo hành.");
            if (!CanChangeStatus(request.Status, dto.NewStatus))
                return (false, $"Không thể chuyển từ {request.Status} sang {dto.NewStatus}.");

            var decisions = (dto.Items ?? new List<WarrantyResolutionItemDto>())
                .GroupBy(item => item.WarrantyRequestItem_Id)
                .ToDictionary(group => group.Key, group => group.First());
            var replacements = new Dictionary<long, ProductDetail>();
            var affectedProductIds = new HashSet<int>();

            if (dto.NewStatus == WarrantyStatus.Repairing
                && decisions.Values.Any(item => item.Resolution is not WarrantyResolution.None and not WarrantyResolution.Repair))
                return (false, "Phương án xử lý không phù hợp với trạng thái sửa chữa.");

            if (dto.NewStatus == WarrantyStatus.Replacing)
            {
                foreach (var item in request.Items.Where(item => item.ApprovedQuantity > 0))
                {
                    if (!decisions.TryGetValue(item.WarrantyRequestItem_Id, out var decision))
                        return (false, "Vui lòng chọn sản phẩm thay thế cho từng sản phẩm được duyệt.");
                    if (decision.Resolution != WarrantyResolution.Replace)
                        return (false, "Trạng thái đang đổi sản phẩm chỉ chấp nhận phương án đổi sản phẩm.");
                    if (!decision.ReplacementProductDetail_Id.HasValue || decision.ReplacementQuantity <= 0 || decision.ReplacementQuantity > item.ApprovedQuantity)
                        return (false, "Thông tin cấu hình và số lượng sản phẩm đổi không hợp lệ.");
                    var productDetail = await _context.ProductDetails.FindAsync(decision.ReplacementProductDetail_Id.Value);
                    if (productDetail == null || productDetail.Quantity < decision.ReplacementQuantity)
                        return (false, "Cấu hình sản phẩm dùng để đổi không tồn tại hoặc không đủ tồn kho.");
                    replacements[item.WarrantyRequestItem_Id] = productDetail;
                }
            }

            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            try
            {
                request.Status = dto.NewStatus;
                request.AdminNote = dto.AdminNote?.Trim() ?? request.AdminNote;
                if (dto.NewStatus == WarrantyStatus.Received) request.ReceivedAt = DateTime.Now;

                foreach (var item in request.Items.Where(item => item.ApprovedQuantity > 0))
                {
                    if (decisions.TryGetValue(item.WarrantyRequestItem_Id, out var decision))
                    {
                        item.Resolution = decision.Resolution;
                        item.AdminNote = decision.AdminNote?.Trim() ?? item.AdminNote;
                        item.ReplacementProductDetail_Id = decision.ReplacementProductDetail_Id;
                        item.ReplacementQuantity = decision.ReplacementQuantity;
                    }
                    else if (dto.NewStatus == WarrantyStatus.Repairing)
                    {
                        item.Resolution = WarrantyResolution.Repair;
                    }

                    item.Status = dto.NewStatus;

                    if (dto.NewStatus == WarrantyStatus.Replacing
                        && item.Resolution == WarrantyResolution.Replace
                        && !item.ReplacementStockDeducted
                        && replacements.TryGetValue(item.WarrantyRequestItem_Id, out var replacement))
                    {
                        replacement.Quantity -= item.ReplacementQuantity;
                        item.ReplacementStockDeducted = true;
                        affectedProductIds.Add(replacement.Product_Id);
                    }
                }

                if (dto.NewStatus == WarrantyStatus.Completed) request.CompletedAt = DateTime.Now;
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                return (false, "Không thể cập nhật trạng thái yêu cầu bảo hành.");
            }

            foreach (var productId in affectedProductIds) await UpdateProductStockStatusAsync(productId);
            return (true, "Đã cập nhật trạng thái yêu cầu bảo hành.");
        }

        private IQueryable<WarrantyRequest> GetListQuery() => _context.WarrantyRequests.AsNoTracking().Include(request => request.User).Include(request => request.Items);

        private IQueryable<WarrantyRequest> DetailQuery() => _context.WarrantyRequests
            .AsNoTracking()
            .Include(request => request.User)
            .Include(request => request.Images)
            .Include(request => request.Items).ThenInclude(item => item.OrderDetail).ThenInclude(item => item.ProductDetails!).ThenInclude(item => item.Product)
            .Include(request => request.Items).ThenInclude(item => item.OrderDetail).ThenInclude(item => item.ProductDetails!).ThenInclude(item => item.Size)
            .Include(request => request.Items).ThenInclude(item => item.OrderDetail).ThenInclude(item => item.ProductDetails!).ThenInclude(item => item.Variant);

        private static WarrantyRequestListResponseDto MapList(WarrantyRequest request) => new()
        {
            WarrantyRequest_Id = request.WarrantyRequest_Id,
            Order_Id = request.Order_Id,
            User_Id = request.User_Id,
            CustomerName = request.User.Fullname,
            Email = request.User.Email,
            Status = request.Status.ToString(),
            Reason = request.Reason,
            RequestedAt = request.RequestedAt,
            ItemCount = request.Items.Count
        };

        private static WarrantyRequestDetailResponseDto MapDetail(WarrantyRequest request)
        {
            var result = new WarrantyRequestDetailResponseDto
            {
                WarrantyRequest_Id = request.WarrantyRequest_Id,
                Order_Id = request.Order_Id,
                User_Id = request.User_Id,
                CustomerName = request.User.Fullname,
                Email = request.User.Email,
                Status = request.Status.ToString(),
                Reason = request.Reason,
                RequestedAt = request.RequestedAt,
                ItemCount = request.Items.Count,
                CustomerNote = request.CustomerNote,
                AdminNote = request.AdminNote,
                ReviewedAt = request.ReviewedAt,
                ReceivedAt = request.ReceivedAt,
                CompletedAt = request.CompletedAt,
                ImageUrls = request.Images.Select(image => $"/assets/warranties/{request.WarrantyRequest_Id}/{image.ImagePath}").ToList()
            };

            result.Items = request.Items.Select(item => new WarrantyRequestItemResponseDto
            {
                WarrantyRequestItem_Id = item.WarrantyRequestItem_Id,
                OrderDetail_Id = item.OrderDetail_Id,
                ProductDetail_Id = item.OrderDetail.ProductDetail_Id,
                ProductName = item.OrderDetail.ProductDetails?.Product?.Product_Name ?? "Sản phẩm không xác định",
                ImageUrl = item.OrderDetail.ProductDetails?.Product?.ImageUrl,
                SizeName = item.OrderDetail.ProductDetails?.Size?.Size_Name,
                VariantName = item.OrderDetail.ProductDetails?.Variant?.Variants_Name,
                PurchasedQuantity = item.OrderDetail.Quantity,
                RequestedQuantity = item.RequestedQuantity,
                ApprovedQuantity = item.ApprovedQuantity,
                Status = item.Status.ToString(),
                Resolution = item.Resolution.ToString(),
                AdminNote = item.AdminNote,
                ReplacementProductDetail_Id = item.ReplacementProductDetail_Id,
                ReplacementQuantity = item.ReplacementQuantity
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

        private static bool CanChangeStatus(WarrantyStatus current, WarrantyStatus next) => current switch
        {
            WarrantyStatus.Approved or WarrantyStatus.PartiallyApproved => next is WarrantyStatus.AwaitingProduct or WarrantyStatus.Canceled,
            WarrantyStatus.AwaitingProduct => next is WarrantyStatus.Received or WarrantyStatus.Canceled,
            WarrantyStatus.Received => next == WarrantyStatus.Inspecting,
            WarrantyStatus.Inspecting => next is WarrantyStatus.Repairing or WarrantyStatus.Replacing or WarrantyStatus.Rejected,
            WarrantyStatus.Repairing or WarrantyStatus.Replacing => next == WarrantyStatus.ReturningToCustomer,
            WarrantyStatus.ReturningToCustomer => next == WarrantyStatus.Completed,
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
            var product = await _context.Products
                .Include(item => item.ProductDetails)
                .FirstOrDefaultAsync(item => item.Product_Id == productId);
            if (product == null) return;

            var hasStock = product.ProductDetails?.Any(item => item.Quantity > 0) == true;
            if (hasStock && product.Status == StatusProduct.OutOfStock) product.Status = StatusProduct.Selling;
            else if (!hasStock && product.Status == StatusProduct.Selling) product.Status = StatusProduct.OutOfStock;
            await _context.SaveChangesAsync();
        }
    }
}
