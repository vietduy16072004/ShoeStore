using BEShoe.Data;
using BEShoe.DTO;
using BEShoe.Interfaces;
using BEShoe.Models;
using Microsoft.EntityFrameworkCore;

namespace BEShoe.Services
{
    public class SizeService : ISizeService
    {
        private readonly ApplicationDbContext _context;

        public SizeService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<object>> GetAllAsync()
        {
            return await _context.Sizes
                .OrderBy(s => s.Size_Name)
                .Select(s => new
                {
                    s.Size_Id,
                    s.Size_Name
                })
                .ToListAsync<object>();
        }

        public async Task<(bool Success, string Message, Size? Data)> CreateAsync(SizeDto dto)
        {
            if (await _context.Sizes.AnyAsync(s => s.Size_Name == dto.Size_Name))
            {
                return (false, $"Size '{dto.Size_Name}' đã tồn tại!", null);
            }

            var size = new Size { Size_Name = dto.Size_Name };
            _context.Sizes.Add(size);
            await _context.SaveChangesAsync();

            return (true, "Thêm size mới thành công!", size);
        }

        public async Task<(bool Success, string Message, Size? Data)> UpdateAsync(int id, SizeDto dto)
        {
            if (await _context.Sizes.AnyAsync(s => s.Size_Name == dto.Size_Name && s.Size_Id != id))
            {
                return (false, $"Size '{dto.Size_Name}' đã tồn tại!", null);
            }

            var size = await _context.Sizes.FindAsync(id);
            if (size == null) return (false, "Không tìm thấy Size!", null);

            size.Size_Name = dto.Size_Name;
            _context.Sizes.Update(size);
            await _context.SaveChangesAsync();

            return (true, "Cập nhật size thành công!", size);
        }

        public async Task<(bool Success, string Message)> DeleteAsync(int id)
        {
            var size = await _context.Sizes.FindAsync(id);
            if (size == null) return (false, "Không tìm thấy Size!");

            // Kiểm tra xem size này đã được dùng trong cấu hình chi tiết sản phẩm chưa
            bool inUse = await _context.ProductDetails.AnyAsync(pd => pd.Size_Id == id);
            if (inUse)
            {
                return (false, $"Không thể xóa Size '{size.Size_Name}' vì đang có sản phẩm sử dụng.");
            }

            _context.Sizes.Remove(size);
            await _context.SaveChangesAsync();
            return (true, "Xóa size thành công!");
        }
    }
}
