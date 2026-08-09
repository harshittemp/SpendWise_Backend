using Microsoft.EntityFrameworkCore;
using SpendWise.Domain.Entities;
using SpendWise.Domain.Enums;
using SpendWise.Infrastructure.Data;

namespace SpendWise.API.Services
{
    public class DashboardService
    {
        private readonly SpendWiseDbContext _context;

        public DashboardService(SpendWiseDbContext context)
        {
            _context = context;
        }

        public async Task<object> GetDashboardSummaryAsync(int userId)
        {
            var now = DateTime.UtcNow;
            var monthStart = new DateTime(now.Year, now.Month, 1);
            var monthEnd = monthStart.AddMonths(1).AddDays(-1);
            var lastMonthStart = monthStart.AddMonths(-1);
            var lastMonthEnd = monthStart.AddDays(-1);

            // Current month totals
            var currentIncome = await _context.Transactions
                .Where(t => t.Account!.UserId == userId
                    && t.Type == TransactionType.Income
                    && t.TransactionDate >= monthStart
                    && t.TransactionDate <= monthEnd)
                .SumAsync(t => t.Amount);

            var currentExpense = await _context.Transactions
                .Where(t => t.Account!.UserId == userId
                    && t.Type == TransactionType.Expense
                    && t.TransactionDate >= monthStart
                    && t.TransactionDate <= monthEnd)
                .SumAsync(t => t.Amount);

            // Last month totals
            var lastIncome = await _context.Transactions
                .Where(t => t.Account!.UserId == userId
                    && t.Type == TransactionType.Income
                    && t.TransactionDate >= lastMonthStart
                    && t.TransactionDate <= lastMonthEnd)
                .SumAsync(t => t.Amount);

            var lastExpense = await _context.Transactions
                .Where(t => t.Account!.UserId == userId
                    && t.Type == TransactionType.Expense
                    && t.TransactionDate >= lastMonthStart
                    && t.TransactionDate <= lastMonthEnd)
                .SumAsync(t => t.Amount);

            var totalBalance = await _context.Accounts
                .Where(a => a.UserId == userId)
                .SumAsync(a => a.Balance);

            var transactionsCount = await _context.Transactions
                .CountAsync(t => t.Account!.UserId == userId
                    && t.TransactionDate >= monthStart
                    && t.TransactionDate <= monthEnd);

            var accountsCount = await _context.Accounts
                .CountAsync(a => a.UserId == userId);

            var budgetsCount = await _context.Budgets
                .CountAsync(b => b.UserId == userId && b.Month == now.Month && b.Year == now.Year);

            var categoriesCount = await _context.Categories
                .CountAsync(c => c.UserId == userId || c.UserId == 0);

            return new
            {
                TotalBalance = totalBalance,
                TotalIncome = currentIncome,
                TotalExpense = currentExpense,
                TransactionsCount = transactionsCount,
                AccountsCount = accountsCount,
                BudgetsCount = budgetsCount,
                CategoriesCount = categoriesCount,
                MonthlyChange = new
                {
                    Income = currentIncome - lastIncome,
                    Expense = currentExpense - lastExpense,
                    Balance = (currentIncome - currentExpense) - (lastIncome - lastExpense)
                }
            };
        }

        public async Task<object> GetMonthlySpendingAsync(int userId, int year)
        {
            var monthlyData = new List<object>();
            var monthNames = new[] { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };

            for (int month = 1; month <= 12; month++)
            {
                var startDate = new DateTime(year, month, 1);
                var endDate = startDate.AddMonths(1).AddDays(-1);

                var expense = await _context.Transactions
                    .Where(t => t.Account!.UserId == userId
                        && t.Type == TransactionType.Expense
                        && t.TransactionDate >= startDate
                        && t.TransactionDate <= endDate)
                    .SumAsync(t => t.Amount);

                monthlyData.Add(new
                {
                    month = monthNames[month - 1],
                    amount = expense
                });
            }

            return new
            {
                labels = monthNames,
                datasets = new[]
                {
                    new
                    {
                        label = "Monthly Spending",
                        data = monthlyData.Select(d => ((dynamic)d).amount).ToList(),
                        backgroundColor = "#667eea",
                        borderColor = "#764ba2"
                    }
                }
            };
        }

        public async Task<List<Transaction>> GetRecentTransactionsAsync(int userId, int limit)
        {
            return await _context.Transactions
                .Include(t => t.Category)
                .Include(t => t.Account)
                .Where(t => t.Account!.UserId == userId)
                .OrderByDescending(t => t.TransactionDate)
                .Take(limit)
                .ToListAsync();
        }
    }
}