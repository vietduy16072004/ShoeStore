using System.ComponentModel.DataAnnotations;

namespace BEShoe.DTO
{
    public class BrandDto
    {
        public int Brand_Id { get; set; }

        [Required(ErrorMessage = "Tên thương hiệu không được để trống")]
        [StringLength(100, ErrorMessage = "Tên thương hiệu tối đa 100 ký tự")]
        public string Brand_Name { get; set; } = string.Empty;
    }
}
