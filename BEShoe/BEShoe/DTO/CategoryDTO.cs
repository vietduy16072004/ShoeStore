using System.ComponentModel.DataAnnotations;

namespace BEShoe.DTO
{
    public class CategoryDto
    {
        public int Category_Id { get; set; }

        [Required(ErrorMessage = "Tên danh mục không được để trống")]
        [StringLength(100, ErrorMessage = "Tên danh mục tối đa 100 ký tự")]
        public string Category_Name { get; set; } = string.Empty;
    }
}
