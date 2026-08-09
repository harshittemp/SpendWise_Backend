using Microsoft.EntityFrameworkCore;
using SpendWise.Domain.Entities;
using SpendWise.Domain.Enums;
using SpendWise.Infrastructure.Data;

namespace SpendWise.API.Services
{
    public class BudgetService
    {
        private readonly SpendWiseDbContext _context;

        public BudgetService(SpendWiseDbContext context)
        {
            _context = context;
        }

        public async Task<List<Budget>> GetBudgetsAsync(int userId)
        {
            return await _context.Budgets
                .Include(b => b.Category)
                .Where(b => b.UserId == userId)
                .OrderBy(b => b.Year)
                .ThenBy(b => b.Month)
                .ToListAsync();
        }

        public async Task<List<Budget>> GetBudgetsByMonthAsync(int userId, int month, int year)
        {
            return await _context.Budgets
                .Include(b => b.Category)
                .Where(b => b.UserId == userId && b.Month == month && b.Year == year)
                .OrderBy(b => b.Category!.Name)
                .ToListAsync();
        }

        public async Task<Budget> CreateBudgetAsync(int userId, int categoryId, decimal limitAmount, int month, int year)
        {
            var budget = new Budget
            {
                UserId = userId,
                CategoryId = categoryId,
                LimitAmount = limitAmount,
                UsedAmount = 0,
                Month = month,
                Year = year
            };

            _context.Budgets.Add(budget);
            await _context.SaveChangesAsync();

            return budget;
        }

        public async Task<Budget?> UpdateBudgetAsync(int userId, int budgetId, decimal limitAmount)
        {
            var budget = await _context.Budgets
                .FirstOrDefaultAsync(b => b.Id == budgetId && b.UserId == userId);

            if (budget == null)
                return null;

            budget.LimitAmount = limitAmount;
            await _context.SaveChangesAsync();

            return budget;
        }

        public async Task<bool> DeleteBudgetAsync(int userId, int budgetId)
        {
            var budget = await _context.Budgets
                .FirstOrDefaultAsync(b => b.Id == budgetId && b.UserId == userId);

            if (budget == null)
                return false;

            _context.Budgets.Remove(budget);
            await _context.SaveChangesAsync();

            return true;
        }

        public async Task<object> GetBudgetUtilizationAsync(int userId)
        {
            var now = DateTime.UtcNow;
            var budgets = await GetBudgetsByMonthAsync(userId, now.Month, now.Year);

            var results = new List<object>();

            foreach (var budget in budgets)
            {
                results.Add(new
                {
                    BudgetId = budget.Id,
                    CategoryName = budget.Category?.Name ?? "Unknown",
                    Allocated = budget.LimitAmount,
                    Spent = budget.UsedAmount,
                    Remaining = budget.LimitAmount - budget.UsedAmount,
                    PercentageUsed = budget.UtilizationPercentage
                });
            }

            return results.OrderByDescending(b => ((dynamic)b).PercentageUsed).ToList();
        }

        public async Task<List<object>> GetBudgetAlertsAsync(int userId)
        {
            var utilization = await GetBudgetUtilizationAsync(userId) as List<object>;
            if (utilization == null) return new List<object>();

            return utilization
                .Where(b => ((dynamic)b).PercentageUsed >= 80)
                .ToList();
        }

        public async Task UpdateBudgetUsageAsync(int userId, int categoryId, decimal amount, DateTime transactionDate)
        {
            var budget = await _context.Budgets
                .FirstOrDefaultAsync(b => b.UserId == userId
                    && b.CategoryId == categoryId
                    && b.Month == transactionDate.Month
                    && b.Year == transactionDate.Year);

            if (budget != null)
            {
                budget.UsedAmount += amount;
                await _context.SaveChangesAsync();
            }
        }
    }
}