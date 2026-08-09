using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SpendWise.API.Services;
using System.Security.Claims;

namespace SpendWise.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AccountController : ControllerBase
{
    private readonly AccountService _accountService;

    public AccountController(AccountService accountService)
    {
        _accountService = accountService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAccounts()
    {
        var userId = GetUserId();

        var accounts = await _accountService
            .GetAccountsAsync(userId);

        return Ok(accounts.Select(x => new
        {
            x.Id,
            x.Name,
            x.Currency,
            x.Balance,
            x.CreatedAt
        }));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetAccount(int id)
    {
        var userId = GetUserId();

        var account = await _accountService
            .GetAccountAsync(userId, id);

        if (account == null)
        {
            return NotFound(new
            {
                message = "Account not found."
            });
        }

        return Ok(new
        {
            account.Id,
            account.Name,
            account.Currency,
            account.Balance,
            account.CreatedAt
        });
    }

    [HttpPost]
    public async Task<IActionResult> CreateAccount(
        CreateAccountRequest request)
    {
        var userId = GetUserId();

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new
            {
                message = "Account name is required."
            });
        }

        if (request.InitialBalance < 0)
        {
            return BadRequest(new
            {
                message = "Initial balance cannot be negative."
            });
        }

        var account = await _accountService.CreateAccountAsync(
            userId,
            request.Name,
            request.Currency,
            request.InitialBalance);

        return CreatedAtAction(
            nameof(GetAccount),
            new { id = account.Id },
            new
            {
                account.Id,
                account.Name,
                account.Currency,
                account.Balance
            });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteAccount(int id)
    {
        var userId = GetUserId();

        var deleted = await _accountService
            .DeleteAccountAsync(userId, id);

        if (!deleted)
        {
            return NotFound(new
            {
                message = "Account not found."
            });
        }

        return NoContent();
    }

    private int GetUserId()
    {
        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (!int.TryParse(userId, out var id))
        {
            throw new UnauthorizedAccessException();
        }

        return id;
    }
}

public class CreateAccountRequest
{
    public string Name { get; set; } = string.Empty;

    public string Currency { get; set; } = "INR";

    public decimal InitialBalance { get; set; }
}