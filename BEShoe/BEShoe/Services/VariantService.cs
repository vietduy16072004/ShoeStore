using BEShoe.Data;
using BEShoe.DTO;
using BEShoe.Interfaces;
using BEShoe.Models;
using Microsoft.EntityFrameworkCore;

namespace BEShoe.Services
{
    public class VariantService : IVariantService
    {
        private readonly ApplicationDbContext _context;

        public VariantService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<object>> GetAllAsync()
        {
            return await _context.Variants
                .OrderByDescending(v => v.Variants_Id)
                .Select(v => new
                {
                    v.Variants_Id,
                    v.Variants_Name
                })
                .ToListAsync<object>();
        }

        public async Task<(bool Success, string Message, Variant? Data)> CreateAsync(VariantDto dto)
        {
            if (await _context.Variants.AnyAsync(v => v.Variants_Name == dto.Variants_Name))
            {
                return (false, $"Màu/Biến thể '{dto.Variants_Name}' đã tồn tại!", null);
            }

            var variant = new Variant { Variants_Name = dto.Variants_Name };
            _context.Variants.Add(variant);
            await _context.SaveChangesAsync();

            return (true, "Thêm biến thể thành công!", variant);
        }

        public async Task<(bool Success, string Message, Variant? Data)> UpdateAsync(int id, VariantDto dto)
        {
            if (await _context.Variants.AnyAsync(v => v.Variants_Name == dto.Variants_Name && v.Variants_Id != id))
            {
                return (false, $"Màu/Biến thể '{dto.Variants_Name}' đã tồn tại!", null);
            }

            var variant = await _context.Variants.FindAsync(id);
            if (variant == null) return (false, "Không tìm thấy biến thể!", null);

            variant.Variants_Name = dto.Variants_Name;
            _context.Variants.Update(variant);
            await _context.SaveChangesAsync();

            return (true, "Cập nhật biến thể thành công!", variant);
        }

        public async Task<(bool Success, string Message)> DeleteAsync(int id)
        {
            var variant = await _context.Variants.FindAsync(id);
            if (variant == null) return (false, "Không tìm thấy biến thể!");

            // Kiểm tra xem variant này có đang được sử dụng trong ProductDetail không
            bool inUse = await _context.ProductDetails.AnyAsync(pd => pd.Variants_Id == id);
            if (inUse)
            {
                return (false, $"Không thể xóa Biến thể '{variant.Variants_Name}' vì đang có sản phẩm sử dụng.");
            }

            _context.Variants.Remove(variant);
            await _context.SaveChangesAsync();
            return (true, "Xóa biến thể thành công!");
        }
    }
}
