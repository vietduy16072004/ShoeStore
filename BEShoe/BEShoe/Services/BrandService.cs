using BEShoe.Data;
using BEShoe.DTO;
using BEShoe.Interfaces;
using BEShoe.Models;
using Microsoft.EntityFrameworkCore;

namespace BEShoe.Services
{
    public class BrandService : IBrandService
    {
        private readonly ApplicationDbContext _context;
        public BrandService(ApplicationDbContext context) => _context = context;

        public async Task<IEnumerable<object>> GetAllAsync()
        {
            return await _context.Brands.Include(b => b.Products).OrderByDescending(b => b.Brand_Id)
                .Select(b => new { b.Brand_Id, b.Brand_Name, ProductCount = b.Products != null ? b.Products.Count : 0 })
                .ToListAsync<object>();
        }

        public async Task<Brand?> GetByIdAsync(int id) => await _context.Brands.FindAsync(id);

        public async Task<(bool Success, string Message, Brand? Data)> CreateAsync(BrandDto dto)
        {
            if (await _context.Brands.AnyAsync(b => b.Brand_Name == dto.Brand_Name))
                return (false, $"Thương hiệu '{dto.Brand_Name}' đã tồn tại!", null);

            var brand = new Brand { Brand_Name = dto.Brand_Name };
            _context.Brands.Add(brand);
            await _context.SaveChangesAsync();
            return (true, "Thêm thương hiệu thành công!", brand);
        }

        public async Task<(bool Success, string Message, Brand? Data)> UpdateAsync(int id, BrandDto dto)
        {
            if (await _context.Brands.AnyAsync(b => b.Brand_Name == dto.Brand_Name && b.Brand_Id != id))
                return (false, $"Thương hiệu '{dto.Brand_Name}' đã tồn tại ở mục khác!", null);

            var brand = await _context.Brands.FindAsync(id);
            if (brand == null) return (false, "Không tìm thấy thương hiệu!", null);

            brand.Brand_Name = dto.Brand_Name;
            _context.Brands.Update(brand);
            await _context.SaveChangesAsync();
            return (true, "Cập nhật thương hiệu thành công!", brand);
        }

        public async Task<(bool Success, string Message)> DeleteAsync(int id)
        {
            var brand = await _context.Brands.Include(b => b.Products).FirstOrDefaultAsync(b => b.Brand_Id == id);
            if (brand == null) return (false, "Không tìm thấy thương hiệu!");
            if (brand.Products != null && brand.Products.Any()) return (false, $"Không thể xóa '{brand.Brand_Name}' vì đang có {brand.Products.Count} sản phẩm.");

            _context.Brands.Remove(brand);
            await _context.SaveChangesAsync();
            return (true, "Xóa thương hiệu thành công!");
        }
    }
}
