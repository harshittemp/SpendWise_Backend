using Microsoft.EntityFrameworkCore;
using SpendWise.Domain.Entities;
using SpendWise.Domain.Enums;
using SpendWise.Infrastructure.Data;

namespace SpendWise.API.Services
{
    public class TransactionService
    {
        private readonly SpendWiseDbContext _context;
        private readonly AccountService _accountService;

        public TransactionService(SpendWiseDbContext context, AccountService accountService)
        {
            _context = context;
            _accountService = accountService;
        }

        public async Task<List<Transaction>> GetTransactionsAsync(
            int userId,
            DateTime? startDate = null,
            DateTime? endDate = null,
            TransactionType? type = null,
            int? categoryId = null,
            int? accountId = null,
            string? search = null,
            int? page = null,
            int? pageSize = null)
        {
            var query = _context.Transactions
                .Include(t => t.Category)
                .Include(t => t.Account)
                .Where(t => t.Account!.UserId == userId);

            if (startDate.HasValue)
                query = query.Where(t => t.TransactionDate >= startDate.Value);

            if (endDate.HasValue)
                query = query.Where(t => t.TransactionDate <= endDate.Value);

            if (type.HasValue)
                query = query.Where(t => t.Type == type.Value);

            if (categoryId.HasValue)
                query = query.Where(t => t.CategoryId == categoryId.Value);

            if (accountId.HasValue)
                query = query.Where(t => t.AccountId == accountId.Value);

            if (!string.IsNullOrEmpty(search))
                query = query.Where(t =>
                    t.Description != null && t.Description.Contains(search));

            query = query.OrderByDescending(t => t.TransactionDate);

            if (page.HasValue && pageSize.HasValue)
            {
                query = query.Skip((page.Value - 1) * pageSize.Value)
                    .Take(pageSize.Value);
            }

            return await query.ToListAsync();
        }

        public async Task<Transaction?> GetTransactionByIdAsync(int userId, long transactionId)
        {
            return await _context.Transactions
                .Include(t => t.Category)
                .Include(t => t.Account)
                .FirstOrDefaultAsync(t => t.Id == transactionId && t.Account!.UserId == userId);
        }

        public async Task<Transaction> CreateTransactionAsync(
            int userId,
            int accountId,
            int categoryId,
            decimal amount,
            TransactionType type,
            string description,
            DateTime transactionDate,
            bool isRecurring = false)
        {
            // Validate account exists
            var account = await _context.Accounts
                .FirstOrDefaultAsync(a => a.Id == accountId && a.UserId == userId)
                ?? throw new Exception("Account not found.");

            // Validate category exists
            var category = await _context.Categories
                .FirstOrDefaultAsync(c => c.Id == categoryId && (c.UserId == userId || c.UserId == 0))
                ?? throw new Exception("Category not found.");

            var transaction = new Transaction
            {
                AccountId = accountId,
                CategoryId = categoryId,
                Amount = amount,
                Type = type,
                Description = description,
                TransactionDate = transactionDate,
                IsRecurring = isRecurring,
                CreatedAt = DateTime.UtcNow
            };

            // Update account balance
            if (type == TransactionType.Income)
                account.Balance += amount;
            else
                account.Balance -= amount;

            _context.Transactions.Add(transaction);
            await _context.SaveChangesAsync();

            // Update budget usage
            await UpdateBudgetUsageAsync(userId, categoryId, amount, transactionDate);

            return transaction;
        }

        public async Task<bool> DeleteTransactionAsync(int userId, long transactionId)
        {
            var transaction = await GetTransactionByIdAsync(userId, transactionId);

            if (transaction == null)
            {
                return false;
            }

            // Reverse the transaction effect on account
            var account = await _context.Accounts
                .FirstOrDefaultAsync(a => a.Id == transaction.AccountId && a.UserId == userId);

            if (account != null)
            {
                if (transaction.Type == TransactionType.Income)
                    account.Balance -= transaction.Amount;
                else
                    account.Balance += transaction.Amount;
            }

            _context.Transactions.Remove(transaction);
            await _context.SaveChangesAsync();

            return true;
        }

        public async Task<decimal> GetTotalIncomeAsync(int userId, DateTime? startDate = null, DateTime? endDate = null)
        {
            var query = _context.Transactions
                .Where(t => t.Account!.UserId == userId && t.Type == TransactionType.Income);

            if (startDate.HasValue)
                query = query.Where(t => t.TransactionDate >= startDate.Value);

            if (endDate.HasValue)
                query = query.Where(t => t.TransactionDate <= endDate.Value);

            return await query.SumAsync(t => t.Amount);
        }

        public async Task<decimal> GetTotalExpenseAsync(int userId, DateTime? startDate = null, DateTime? endDate = null)
        {
            var query = _context.Transactions
                .Where(t => t.Account!.UserId == userId && t.Type == TransactionType.Expense);

            if (startDate.HasValue)
                query = query.Where(t => t.TransactionDate >= startDate.Value);

            if (endDate.HasValue)
                query = query.Where(t => t.TransactionDate <= endDate.Value);

            return await query.SumAsync(t => t.Amount);
        }

        private async Task UpdateBudgetUsageAsync(int userId, int categoryId, decimal amount, DateTime transactionDate)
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