using Microsoft.EntityFrameworkCore;
using SpendWise.Domain.Entities;
using SpendWise.Infrastructure.Data;

namespace SpendWise.API.Services
{
    public class AccountService
    {
        private readonly SpendWiseDbContext _context;

        public AccountService(SpendWiseDbContext context)
        {
            _context = context;
        }

        public async Task<List<Account>> GetAccountsAsync(int userId)
        {
            return await _context.Accounts
                .Where(a => a.UserId == userId)
                .OrderBy(a => a.Name)
                .ToListAsync();
        }

        public async Task<Account?> GetAccountAsync(int userId, int accountId)
        {
            return await _context.Accounts
                .FirstOrDefaultAsync(a => a.Id == accountId && a.UserId == userId);
        }

        public async Task<Account> CreateAccountAsync(int userId, string name, string currency, decimal initialBalance)
        {
            var account = new Account
            {
                Name = name,
                Currency = currency,
                Balance = initialBalance,
                UserId = userId,
                CreatedAt = DateTime.UtcNow
            };

            _context.Accounts.Add(account);
            await _context.SaveChangesAsync();

            return account;
        }

        public async Task<bool> DeleteAccountAsync(int userId, int accountId)
        {
            var account = await GetAccountAsync(userId, accountId);

            if (account == null)
            {
                return false;
            }

            // Check if account has transactions
            var hasTransactions = await _context.Transactions
                .AnyAsync(t => t.AccountId == accountId);

            if (hasTransactions)
            {
                throw new InvalidOperationException("Cannot delete account with existing transactions.");
            }

            _context.Accounts.Remove(account);
            await _context.SaveChangesAsync();

            return true;
        }

        public async Task<Account> UpdateAccountBalanceAsync(int accountId, decimal amount)
        {
            var account = await _context.Accounts
                .FirstOrDefaultAsync(a => a.Id == accountId);

            if (account == null)
            {
                throw new Exception("Account not found.");
            }

            account.Balance += amount;
            await _context.SaveChangesAsync();

            return account;
        }
    }
}