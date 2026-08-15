using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace BEShoe.DTO
{
    public class CommentCreateRequestDto
    {
        [Required(ErrorMessage = "Thiếu thông tin sản phẩm.")]
        public int Product_Id { get; set; }

        [Required(ErrorMessage = "Nội dung bình luận không được để trống.")]
        [StringLength(500)]
        public string Comment { get; set; } = string.Empty;
    }

    public class CommentReplyRequestDto
    {
        [Required(ErrorMessage = "Thiếu thông tin bình luận gốc.")]
        public int Parent_Id { get; set; } // Đã đổi tên

        [Required(ErrorMessage = "Nội dung trả lời không được để trống.")]
        [StringLength(500)]
        public string Comment { get; set; } = string.Empty;
    }

    public class CommentResponseDto
    {
        public int Comment_Id { get; set; }
        public int Product_Id { get; set; }
        public Guid User_Id { get; set; }
        public string Fullname { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string Comment { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public bool IsRead { get; set; }

        public List<CommentResponseDto>? Replies { get; set; }
    }

    public class ProductCommentUnreadSummaryDto
    {
        public int Product_Id { get; set; }
        public string Product_Name { get; set; } = string.Empty;
        public int UnreadCount { get; set; }
    }
}
