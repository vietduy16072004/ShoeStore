using System.ComponentModel.DataAnnotations;

namespace BEShoe.DTO
{
    public class VariantDto
    {
        public int Variants_Id { get; set; }

        [Required(ErrorMessage = "Tên biến thể/màu sắc không được để trống")]
        [StringLength(50, ErrorMessage = "Tên màu sắc tối đa 50 ký tự")]
        public string Variants_Name { get; set; } = string.Empty;
    }
}
