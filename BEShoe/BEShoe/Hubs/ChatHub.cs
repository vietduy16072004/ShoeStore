using BEShoe.Data;
using BEShoe.Models;
using BEShoe.Services.ExternalServices;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace BEShoe.Hubs
{
    public class ChatHub : Hub
    {
        private const string ManageChatPermission = "MANAGE_CHAT";

        private readonly ApplicationDbContext _context;
        private readonly GeminiApiService _geminiService;

        public ChatHub(ApplicationDbContext context, GeminiApiService geminiService)
        {
            _context = context;
            _geminiService = geminiService;
        }

        // 1. Khi Khách hoặc Admin mở khung chat sẽ gọi hàm này để kết nối vào phòng (Room)
        public async Task JoinSession(Guid sessionId)
        {
            // Thêm người dùng vào nhóm có tên là ID của phiên chat
            await Groups.AddToGroupAsync(Context.ConnectionId, sessionId.ToString());
        }

        // 2. Admin gọi hàm này khi vừa đăng nhập để nhận thông báo từ mọi khách hàng
        public async Task JoinAdminGroup()
        {
            if (!CanManageChat())
                throw new HubException("Tài khoản không có quyền quản lý chat.");

            await Groups.AddToGroupAsync(Context.ConnectionId, "AdminGroup");
        }

        // 3. Hàm xử lý gửi nhận tin nhắn
        public async Task SendMessage(Guid sessionId, string senderType, string content)
        {
            // --- A. LƯU DATABASE ---
            var session = await _context.ChatSessions.FindAsync(sessionId);
            var currentUserId = GetCurrentUserId();
            var canManageChat = CanManageChat();

            if (canManageChat && senderType == "Customer")
            {
                throw new HubException("Nhân viên hỗ trợ không sử dụng phiên chat khách hàng.");
            }

            if (senderType == "Admin" && !canManageChat)
            {
                throw new HubException("Tài khoản không có quyền trả lời khách hàng.");
            }

            if (session == null)
            {
                if (senderType == "Admin")
                {
                    throw new HubException("Không tìm thấy phiên chat khách hàng.");
                }

                session = new ChatSession
                {
                    SessionId = sessionId,
                    User_Id = senderType == "Customer" ? currentUserId : null,
                    IsBotActive = true,
                    IsActive = true,
                    ClosedAt = null
                };
                _context.ChatSessions.Add(session);
            }
            else
            {
                if (!session.IsActive)
                {
                    throw new HubException("Phiên chat này đã kết thúc. Vui lòng bắt đầu cuộc trò chuyện mới.");
                }

                if (senderType == "Customer" && session.User_Id == null && currentUserId.HasValue)
                {
                    session.User_Id = currentUserId.Value;
                }
                else if (!canManageChat && session.User_Id.HasValue && session.User_Id != currentUserId)
                {
                    throw new HubException("Bạn không có quyền gửi tin nhắn vào phiên chat này.");
                }
            }

            var msg = new ChatMessage
            {
                SessionId = sessionId,
                SenderType = senderType,
                Content = content,
                Timestamp = DateTime.Now
            };
            _context.ChatMessages.Add(msg);
            session.LastMessageAt = DateTime.Now;
            await _context.SaveChangesAsync();

            // --- B. PHÁT TIN NHẮN CHO MỌI NGƯỜI TRONG PHÒNG XEM ---
            await Clients.Group(sessionId.ToString()).SendAsync("ReceiveMessage", senderType, content);

            // --- C. XỬ LÝ LOGIC AI & ESCALATION (CHUYỂN NHÂN VIÊN) ---
            if (senderType == "Customer" && session.IsBotActive)
            {
                // Danh sách từ khóa báo hiệu khách muốn gặp người thật
                var keywords = new[] { "nhân viên", "admin", "người thật", "hỗ trợ", "tư vấn viên" };

                if (keywords.Any(k => content.ToLower().Contains(k)))
                {
                    // Tắt Bot
                    session.IsBotActive = false;
                    await _context.SaveChangesAsync();

                    // Rung chuông báo cho Admin
                    await Clients.Group("AdminGroup").SendAsync("NotifyAdmin", $"Có khách hàng cần hỗ trợ trực tiếp!", sessionId);

                    // Gửi tin nhắn hệ thống trấn an khách
                    var sysMsg = new ChatMessage { SessionId = sessionId, SenderType = "System", Content = "Đã thông báo cho nhân viên. Bạn vui lòng chờ trong giây lát nhé...", Timestamp = DateTime.Now };
                    _context.ChatMessages.Add(sysMsg);
                    await _context.SaveChangesAsync();
                    await Clients.Group(sessionId.ToString()).SendAsync("ReceiveMessage", "System", sysMsg.Content);
                }
                else
                {
                    // 1. CHUẨN BỊ DỮ LIỆU TỪ DATABASE CHO AI (Kỹ thuật RAG)

                    // 1A. LẤY DỮ LIỆU SẢN PHẨM
                    var productsDb = await _context.Products
                        .Include(p => p.Brand)
                        .Include(p => p.Category)
                        .Include(p => p.ProductDetails)
                            .ThenInclude(pd => pd.Variant)
                        .Include(p => p.ProductDetails)
                            .ThenInclude(pd => pd.Size)
                        .Take(10)
                        .ToListAsync();

                    // Bước 2: Xử lý dữ liệu
                    var availableProducts = productsDb.Select(p =>
                    {
                        // Lấy Tên thương hiệu & Loại giày
                        string brandName = p.Brand?.Brand_Name ?? "Chưa xác định";
                        string categoryName = p.Category?.Category_Name ?? "Chưa xác định";

                        // Lọc các Variant từ danh sách ProductDetail
                        var colors = p.ProductDetails?
                            .Where(pd => pd.Variant != null)
                            .Select(pd => pd.Variant.Variants_Name)
                            .Distinct() ?? new List<string>();
                        string colorStr = colors.Any() ? string.Join(", ", colors) : "Nhiều màu";

                        // Lọc các Size từ danh sách ProductDetail
                        var sizes = p.ProductDetails?
                            .Where(pd => pd.Size != null)
                            .Select(pd => pd.Size.Size_Name)
                            .Distinct() ?? new List<string>();
                        string sizeStr = sizes.Any() ? string.Join(", ", sizes) : "Đủ size";

                        // Gom thành câu hoàn chỉnh
                        return $"[Mã: {p.Product_Id}, Tên: {p.Product_Name}, Thương hiệu: {brandName}, Loại: {categoryName}, Giá: {p.Price:N0}đ, Màu: {colorStr}, Size: {sizeStr}]";
                    }).ToList();

                    string productContextString = availableProducts.Any()
                        ? string.Join(" | ", availableProducts)
                        : "Hiện tại shop đang tạm hết hàng.";

                    // 1B. LẤY DỮ LIỆU KHUYẾN MÃI
                    var activeEventsDb = await _context.DiscountEvents
                        .Where(e => e.StartDate <= DateTime.Now && e.EndDate >= DateTime.Now)
                        .ToListAsync();

                    var activeEvents = activeEventsDb.Select(e =>
                    {
                        bool isPercentage = e.DiscountType.ToString() == "1";

                        string discountDisplay = isPercentage
                            ? $"{e.DiscountValue}%"
                            : $"{e.DiscountValue:N0}đ";

                        return $"[Mã sự kiện: {e.Event_Id}, Sự kiện: {e.EventName}, Mức giảm: {discountDisplay}, Áp dụng từ {e.StartDate:dd/MM/yyyy} đến {e.EndDate:dd/MM/yyyy}]";
                    }).ToList();

                    string eventContextString = activeEvents.Any()
                        ? string.Join(" | ", activeEvents)
                        : "Hiện tại không có chương trình khuyến mãi nào.";


                    // 2. GIAO TIẾP VỚI AI VÀ XỬ LÝ KẾT QUẢ

                    var aiResponse = await _geminiService.GetAIResponseAsync(content, productContextString, eventContextString);

                    // Lưu câu trả lời của AI vào Database
                    var aiMsg = new ChatMessage
                    {
                        SessionId = sessionId,
                        SenderType = "AI",
                        Content = aiResponse,
                        Timestamp = DateTime.Now
                    };
                    _context.ChatMessages.Add(aiMsg);
                    await _context.SaveChangesAsync();

                    // Phát câu trả lời của AI về cho Frontend (React)
                    await Clients.Group(sessionId.ToString()).SendAsync("ReceiveMessage", "AI", aiResponse);
                }
            }
        }

        private bool CanManageChat()
        {
            return Context.User?.IsInRole("Admin") == true ||
                Context.User?.HasClaim("permission", ManageChatPermission) == true;
        }

        private Guid? GetCurrentUserId()
        {
            var userIdValue = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return Guid.TryParse(userIdValue, out var userId) ? userId : null;
        }
    }
}
