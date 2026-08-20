using BEShoe.Data;
using BEShoe.DTO;
using BEShoe.Interfaces.Chat;
using BEShoe.Models;
using Microsoft.EntityFrameworkCore;

namespace BEShoe.Services.Chat
{
    public class ChatService : IChatService
    {
        private readonly ApplicationDbContext _context;

        public ChatService(ApplicationDbContext context)
        {
            _context = context;
        }

        // Lấy danh sách các cuộc hội thoại (Sắp xếp tin nhắn mới nhất lên đầu)
        public async Task<IEnumerable<ChatSessionResponseDto>> GetAllSessionsAsync()
        {
            return await _context.ChatSessions
                .Include(s => s.AppUser).ThenInclude(u => u.Role)
                .AsNoTracking() // Tối ưu hóa vì chỉ đọc dữ liệu
                .Where(s => s.AppUser == null || s.AppUser.Role == null || s.AppUser.Role.Role_Name != "Admin")
                .OrderByDescending(s => s.LastMessageAt)
                .Select(s => new ChatSessionResponseDto
                {
                    SessionId = s.SessionId,
                    CustomerName = s.AppUser != null ? s.AppUser.Fullname : "Khách vãng lai",
                    StartedAt = s.StartedAt,
                    LastMessageAt = s.LastMessageAt,
                    IsBotActive = s.IsBotActive,
                    IsAdminHandling = !s.IsBotActive && s.Messages.Any(message => message.SenderType == "Admin"),
                    IsActive = s.IsActive,
                    ClosedAt = s.ClosedAt
                }).ToListAsync();
        }

        public async Task<ChatSessionResponseDto> GetOrCreateUserSessionAsync(Guid userId)
        {
            var session = await _context.ChatSessions
                .Include(s => s.AppUser)
                .OrderByDescending(s => s.LastMessageAt)
                .FirstOrDefaultAsync(s => s.User_Id == userId && s.IsActive);

            if (session == null)
            {
                session = new ChatSession
                {
                    SessionId = Guid.NewGuid(),
                    User_Id = userId,
                    IsBotActive = true,
                    IsActive = true,
                    ClosedAt = null,
                    StartedAt = DateTime.Now,
                    LastMessageAt = DateTime.Now
                };

                _context.ChatSessions.Add(session);
                await _context.SaveChangesAsync();

                session = await _context.ChatSessions
                    .Include(s => s.AppUser)
                    .FirstAsync(s => s.SessionId == session.SessionId);
            }

            var isAdminHandling = false;
            if (!session.IsBotActive)
            {
                isAdminHandling = await _context.ChatMessages.AnyAsync(message =>
                    message.SessionId == session.SessionId && message.SenderType == "Admin");
            }

            return new ChatSessionResponseDto
            {
                SessionId = session.SessionId,
                CustomerName = session.AppUser != null ? session.AppUser.Fullname : "Khách hàng",
                StartedAt = session.StartedAt,
                LastMessageAt = session.LastMessageAt,
                IsBotActive = session.IsBotActive,
                IsAdminHandling = isAdminHandling,
                IsActive = session.IsActive,
                ClosedAt = session.ClosedAt
            };
        }

        public async Task<ChatSessionResponseDto> StartNewUserSessionAsync(Guid userId)
        {
            var now = DateTime.Now;
            var activeSessions = await _context.ChatSessions
                .Where(s => s.User_Id == userId && s.IsActive)
                .ToListAsync();

            foreach (var activeSession in activeSessions)
            {
                activeSession.IsActive = false;
                activeSession.ClosedAt = now;
                activeSession.LastMessageAt = now;
            }

            var session = new ChatSession
            {
                SessionId = Guid.NewGuid(),
                User_Id = userId,
                IsBotActive = true,
                IsActive = true,
                ClosedAt = null,
                StartedAt = now,
                LastMessageAt = now
            };

            _context.ChatSessions.Add(session);
            await _context.SaveChangesAsync();

            session = await _context.ChatSessions
                .Include(s => s.AppUser)
                .FirstAsync(s => s.SessionId == session.SessionId);

            return new ChatSessionResponseDto
            {
                SessionId = session.SessionId,
                CustomerName = session.AppUser != null ? session.AppUser.Fullname : "Khách hàng",
                StartedAt = session.StartedAt,
                LastMessageAt = session.LastMessageAt,
                IsBotActive = session.IsBotActive,
                IsAdminHandling = false,
                IsActive = session.IsActive,
                ClosedAt = session.ClosedAt
            };
        }

        // Lấy lịch sử tin nhắn của 1 phiên chat cụ thể
        public async Task<(bool Success, string Message, IEnumerable<ChatMessageResponseDto> Messages)> GetMessagesHistoryAsync(Guid sessionId, Guid? currentUserId, bool isAdmin)
        {
            var session = await _context.ChatSessions
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.SessionId == sessionId);

            if (session == null)
                return (true, "Phiên chat chưa có tin nhắn.", Enumerable.Empty<ChatMessageResponseDto>());

            if (!isAdmin && session.User_Id.HasValue && session.User_Id != currentUserId)
                return (false, "Bạn không có quyền xem phiên chat này.", Enumerable.Empty<ChatMessageResponseDto>());

            var messages = await _context.ChatMessages
                .Where(m => m.SessionId == sessionId)
                .AsNoTracking()
                .OrderBy(m => m.Timestamp) // Sắp xếp theo thứ tự thời gian từ cũ tới mới
                .Select(m => new ChatMessageResponseDto
                {
                    MessageId = m.MessageId,
                    SenderType = m.SenderType,
                    Content = m.Content,
                    Timestamp = m.Timestamp
                }).ToListAsync();

            return (true, "Thành công", messages);
        }
    }
}
