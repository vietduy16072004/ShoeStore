using BEShoe.Data;
using BEShoe.DTO;
using BEShoe.Interfaces;
using BEShoe.Models;
using Microsoft.EntityFrameworkCore;

namespace BEShoe.Services
{
    public class ProductCommentService : IProductCommentService
    {
        private readonly ApplicationDbContext _context;

        public ProductCommentService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<CommentResponseDto>> GetCommentsByProductIdAsync(int productId)
        {
            var comments = await _context.ProductComments
                .Include(c => c.AppUser).ThenInclude(u => u.Role)
                .Include(c => c.Replies).ThenInclude(r => r.AppUser).ThenInclude(u => u.Role)
                .Where(c => c.Product_Id == productId && c.Parent_Id == null) // Đã dùng Parent_Id
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();

            return comments.Select(c => new CommentResponseDto
            {
                Comment_Id = c.Comment_Id,
                Product_Id = c.Product_Id,
                User_Id = c.User_Id,
                Fullname = c.AppUser?.Fullname ?? "Khách hàng",
                Role = c.AppUser?.Role?.Role_Name ?? "Customer",
                Comment = c.Comment,
                CreatedAt = c.CreatedAt,
                IsRead = c.IsRead,
                Replies = c.Replies.Select(r => new CommentResponseDto
                {
                    Comment_Id = r.Comment_Id,
                    Product_Id = r.Product_Id,
                    User_Id = r.User_Id,
                    Fullname = r.AppUser?.Fullname ?? "Quản trị viên",
                    Role = r.AppUser?.Role?.Role_Name ?? "Admin",
                    Comment = r.Comment,
                    CreatedAt = r.CreatedAt
                }).OrderBy(r => r.CreatedAt).ToList()
            });
        }

        public async Task<(bool Success, string Message)> AddCommentAsync(Guid userId, CommentCreateRequestDto dto)
        {
            var productExists = await _context.Products.AnyAsync(p => p.Product_Id == dto.Product_Id);
            if (!productExists) return (false, "Sản phẩm không tồn tại.");

            var comment = new ProductComment
            {
                Product_Id = dto.Product_Id,
                User_Id = userId,
                Comment = dto.Comment,
                CreatedAt = DateTime.Now,
                IsRead = false,
                Parent_Id = null // Đã dùng Parent_Id
            };

            _context.ProductComments.Add(comment);
            await _context.SaveChangesAsync();

            return (true, "Đã gửi bình luận thành công.");
        }

        public async Task<int> GetUnreadCountAsync()
        {
            return await _context.ProductComments
                .CountAsync(c => c.IsRead == false && c.Parent_Id == null); // Đã dùng Parent_Id
        }

        public async Task<IEnumerable<ProductCommentUnreadSummaryDto>> GetUnreadSummaryAsync()
        {
            return await _context.ProductComments
                .Where(c => !c.IsRead && c.Parent_Id == null)
                .GroupBy(c => new
                {
                    c.Product_Id,
                    ProductName = c.Product != null ? c.Product.Product_Name : string.Empty
                })
                .Select(group => new ProductCommentUnreadSummaryDto
                {
                    Product_Id = group.Key.Product_Id,
                    Product_Name = group.Key.ProductName,
                    UnreadCount = group.Count()
                })
                .OrderByDescending(item => item.UnreadCount)
                .ThenBy(item => item.Product_Name)
                .ToListAsync();
        }

        public async Task<(bool Success, string Message)> MarkAsReadAsync(int commentId)
        {
            var comment = await _context.ProductComments.FindAsync(commentId);
            if (comment != null && !comment.IsRead)
            {
                comment.IsRead = true;
                await _context.SaveChangesAsync();
            }
            return (true, "Đã đọc");
        }

        public async Task<(bool Success, string Message)> ReplyCommentAsync(Guid adminId, CommentReplyRequestDto dto)
        {
            var parentComment = await _context.ProductComments.FindAsync(dto.Parent_Id);
            if (parentComment == null) return (false, "Bình luận gốc không tồn tại hoặc đã bị xóa.");

            var reply = new ProductComment
            {
                Product_Id = parentComment.Product_Id,
                User_Id = adminId,
                Comment = dto.Comment,
                CreatedAt = DateTime.Now,
                IsRead = true,
                Parent_Id = dto.Parent_Id // Đã dùng Parent_Id
            };

            parentComment.IsRead = true;

            _context.ProductComments.Add(reply);
            await _context.SaveChangesAsync();

            return (true, "Đã trả lời bình luận.");
        }

        public async Task<(bool Success, string Message)> DeleteCommentAsync(int commentId)
        {
            var comment = await _context.ProductComments
                .Include(c => c.Replies)
                .FirstOrDefaultAsync(c => c.Comment_Id == commentId);

            if (comment == null) return (false, "Không tìm thấy bình luận.");

            if (comment.Replies.Any())
            {
                _context.ProductComments.RemoveRange(comment.Replies);
            }

            _context.ProductComments.Remove(comment);
            await _context.SaveChangesAsync();

            return (true, "Xóa bình luận thành công.");
        }
    }
}
