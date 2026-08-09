using Microsoft.EntityFrameworkCore;
using SpendWise.Domain.Entities;
using SpendWise.Infrastructure.Data;

namespace SpendWise.API.Services;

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
            .Where(x => x.UserId == userId)
            .OrderBy(x => x.Name)
            .ToListAsync();
    }

    public async Task<Account?> GetAccountAsync(
        int userId,
        int accountId)
    {
        return await _context.Accounts
            .FirstOrDefaultAsync(x =>
                x.Id == accountId &&
                x.UserId == userId);
    }

    public async Task<Account> CreateAccountAsync(
        int userId,
        string name,
        string currency,
        decimal initialBalance)
    {
        var account = new Account
        {
            UserId = userId,
            Name = name,
            Currency = currency,
            Balance = initialBalance,
            CreatedAt = DateTime.UtcNow
        };

        _context.Accounts.Add(account);

        await _context.SaveChangesAsync();

        return account;
    }

    public async Task<bool> DeleteAccountAsync(
        int userId,
        int accountId)
    {
        var account = await GetAccountAsync(userId, accountId);

        if (account == null)
        {
            return false;
        }

        _context.Accounts.Remove(account);

        await _context.SaveChangesAsync();

        return true;
    }
}