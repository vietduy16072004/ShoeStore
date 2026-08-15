using System.ComponentModel.DataAnnotations;

namespace BEShoe.DTO
{
    public class SizeDto
    {
        public int Size_Id { get; set; }

        [Required(ErrorMessage = "Tên/Ký hiệu Size không được để trống")]
        [StringLength(20, ErrorMessage = "Ký hiệu Size tối đa 20 ký tự")]
        public string Size_Name { get; set; } = string.Empty;
    }
}
