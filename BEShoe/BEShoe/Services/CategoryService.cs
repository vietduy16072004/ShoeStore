using BEShoe.Data;
using BEShoe.DTO;
using BEShoe.Interfaces;
using BEShoe.Models;
using Microsoft.EntityFrameworkCore;

namespace BEShoe.Services
{
    public class CategoryService : ICategoryService
    {
        private readonly ApplicationDbContext _context;

        public CategoryService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<object>> GetAllAsync()
        {
            return await _context.Categories
                .Include(c => c.Products)
                .OrderByDescending(c => c.Category_Id)
                .Select(c => new
                {
                    c.Category_Id,
                    c.Category_Name,
                    ProductCount = c.Products != null ? c.Products.Count : 0
                })
                .ToListAsync<object>();
        }

        public async Task<(bool Success, string Message, Category? Data)> CreateAsync(CategoryDto dto)
        {
            if (await _context.Categories.AnyAsync(c => c.Category_Name == dto.Category_Name))
            {
                return (false, $"Danh mục '{dto.Category_Name}' đã tồn tại!", null);
            }

            var category = new Category { Category_Name = dto.Category_Name };
            _context.Categories.Add(category);
            await _context.SaveChangesAsync();

            return (true, "Thêm danh mục thành công!", category);
        }

        public async Task<(bool Success, string Message, Category? Data)> UpdateAsync(int id, CategoryDto dto)
        {
            if (await _context.Categories.AnyAsync(c => c.Category_Name == dto.Category_Name && c.Category_Id != id))
            {
                return (false, $"Danh mục '{dto.Category_Name}' đã tồn tại!", null);
            }

            var category = await _context.Categories.FindAsync(id);
            if (category == null) return (false, "Không tìm thấy danh mục!", null);

            category.Category_Name = dto.Category_Name;
            _context.Categories.Update(category);
            await _context.SaveChangesAsync();

            return (true, "Cập nhật danh mục thành công!", category);
        }

        public async Task<(bool Success, string Message)> DeleteAsync(int id)
        {
            var category = await _context.Categories
                .Include(c => c.Products)
                .FirstOrDefaultAsync(c => c.Category_Id == id);

            if (category == null) return (false, "Không tìm thấy danh mục!");

            if (category.Products != null && category.Products.Any())
            {
                return (false, $"Không thể xóa '{category.Category_Name}' vì đang có {category.Products.Count} sản phẩm.");
            }

            _context.Categories.Remove(category);
            await _context.SaveChangesAsync();
            return (true, "Xóa danh mục thành công!");
        }
    }
}
