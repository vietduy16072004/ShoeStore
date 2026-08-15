using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BEShoe.Models
{
    public class ProductComment
    {
        [Key]
        public int Comment_Id { get; set; }

        public string Comment { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public bool IsRead { get; set; } = false;

        // Khóa ngoại lưu ID của bình luận cha (Gọn gàng hơn)
        public int? Parent_Id { get; set; }

        // Thuộc tính tham chiếu đến đối tượng cha
        [ForeignKey("Parent_Id")]
        public ProductComment? ParentComment { get; set; }

        // Danh sách các câu trả lời con
        public ICollection<ProductComment> Replies { get; set; } = new List<ProductComment>();

        public Guid User_Id { get; set; }
        public User? AppUser { get; set; }

        public int Product_Id { get; set; }
        public Product? Product { get; set; }
    }
}