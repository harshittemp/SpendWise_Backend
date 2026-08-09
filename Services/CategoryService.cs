using Microsoft.EntityFrameworkCore;
using SpendWise.Domain.Entities;
using SpendWise.Infrastructure.Data;

namespace SpendWise.API.Services
{
    public class CategoryService
    {
        private readonly SpendWiseDbContext _context;

        public CategoryService(SpendWiseDbContext context)
        {
            _context = context;
        }

        public async Task<List<Category>> GetCategoriesAsync(int userId)
        {
            return await _context.Categories
                .Where(c => c.UserId == userId || c.UserId == 0)
                .OrderBy(c => c.Name)
                .ToListAsync();
        }

        public async Task<List<Category>> GetCategoriesByTypeAsync(int userId, string type)
        {
            // Add logging to debug
            Console.WriteLine($"Getting categories for userId: {userId}, type: {type}");

            var categories = await _context.Categories
                .Where(c => (c.UserId == userId || c.UserId == 0) && c.IsActive == true)
                .OrderBy(c => c.Name)
                .ToListAsync();

            // If type is "income" or "expense", filter by category name or add a Type field
            // Since your Category entity doesn't have a Type field, we need to filter differently
            // For now, return all categories and filter in the frontend
            // Or you can add logic to determine type based on category name

            Console.WriteLine($"Found {categories.Count} categories");
            return categories;
        }

        public async Task<Category> CreateCategoryAsync(int userId, string name)
        {
            var category = new Category
            {
                Name = name,
                UserId = userId,
                IsActive = true
            };

            _context.Categories.Add(category);
            await _context.SaveChangesAsync();

            return category;
        }

        public async Task<Category?> UpdateCategoryAsync(int userId, int categoryId, string? name, bool? isActive)
        {
            var category = await _context.Categories
                .FirstOrDefaultAsync(c => c.Id == categoryId && c.UserId == userId);

            if (category == null)
                return null;

            if (!string.IsNullOrEmpty(name))
                category.Name = name;

            if (isActive.HasValue)
                category.IsActive = isActive.Value;

            await _context.SaveChangesAsync();
            return category;
        }

        public async Task<bool> DeleteCategoryAsync(int userId, int categoryId)
        {
            var category = await _context.Categories
                .FirstOrDefaultAsync(c => c.Id == categoryId && c.UserId == userId);

            if (category == null)
                return false;

            // Check if category has transactions
            var hasTransactions = await _context.Transactions
                .AnyAsync(t => t.CategoryId == categoryId);

            if (hasTransactions)
            {
                throw new InvalidOperationException("Cannot delete category with existing transactions.");
            }

            _context.Categories.Remove(category);
            await _context.SaveChangesAsync();

            return true;
        }
    }
}