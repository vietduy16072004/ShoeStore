using BEShoe.DTO;

namespace BEShoe.Interfaces
{
    public interface IProductCommentService
    {
        Task<IEnumerable<CommentResponseDto>> GetCommentsByProductIdAsync(int productId);
        Task<(bool Success, string Message)> AddCommentAsync(Guid userId, CommentCreateRequestDto dto);

        Task<int> GetUnreadCountAsync();
        Task<IEnumerable<ProductCommentUnreadSummaryDto>> GetUnreadSummaryAsync();
        Task<(bool Success, string Message)> MarkAsReadAsync(int commentId);
        Task<(bool Success, string Message)> ReplyCommentAsync(Guid adminId, CommentReplyRequestDto dto);
        Task<(bool Success, string Message)> DeleteCommentAsync(int commentId);
    }
}
