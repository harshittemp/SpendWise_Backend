using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using SpendWise.API.Services;
using SpendWise.Domain.Enums;

namespace SpendWise.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TransactionController : ControllerBase
{
    private readonly TransactionService _transactionService;

    public TransactionController(TransactionService transactionService)
    {
        _transactionService = transactionService;
    }

    private int GetUserId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userId, out var id))
        {
            throw new UnauthorizedAccessException();
        }
        return id;
    }

    [HttpGet]
    public async Task<IActionResult> GetTransactions(
        [FromQuery] DateTime? startDate,
        [FromQuery] DateTime? endDate,
        [FromQuery] TransactionType? type,
        [FromQuery] int? categoryId,
        [FromQuery] int? accountId,
        [FromQuery] string? search,
        [FromQuery] int? page,
        [FromQuery] int? pageSize)
    {
        var userId = GetUserId();
        var transactions = await _transactionService.GetTransactionsAsync(
            userId, startDate, endDate, type, categoryId, accountId, search, page, pageSize);
        return Ok(transactions);
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetTransaction(long id)
    {
        var userId = GetUserId();
        var transaction = await _transactionService.GetTransactionByIdAsync(userId, id);

        if (transaction == null)
        {
            return NotFound(new { message = "Transaction not found." });
        }

        return Ok(transaction);
    }

    [HttpPost]
    public async Task<IActionResult> CreateTransaction([FromBody] CreateTransactionRequest request)
    {
        var userId = GetUserId();

        if (string.IsNullOrWhiteSpace(request.Description))
        {
            return BadRequest(new { message = "Description is required." });
        }

        if (request.Amount <= 0)
        {
            return BadRequest(new { message = "Amount must be greater than 0." });
        }

        try
        {
            var transaction = await _transactionService.CreateTransactionAsync(
                userId,
                request.AccountId,
                request.CategoryId,
                request.Amount,
                request.Type,
                request.Description,
                request.TransactionDate ?? DateTime.UtcNow,
                request.IsRecurring);

            return CreatedAtAction(nameof(GetTransaction), new { id = transaction.Id }, transaction);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> DeleteTransaction(long id)
    {
        var userId = GetUserId();
        var deleted = await _transactionService.DeleteTransactionAsync(userId, id);

        if (!deleted)
        {
            return NotFound(new { message = "Transaction not found." });
        }

        return NoContent();
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary()
    {
        var userId = GetUserId();
        var totalIncome = await _transactionService.GetTotalIncomeAsync(userId);
        var totalExpense = await _transactionService.GetTotalExpenseAsync(userId);

        return Ok(new
        {
            TotalIncome = totalIncome,
            TotalExpense = totalExpense,
            Balance = totalIncome - totalExpense
        });
    }
}

public class CreateTransactionRequest
{
    public int AccountId { get; set; }
    public int CategoryId { get; set; }
    public decimal Amount { get; set; }
    public TransactionType Type { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime? TransactionDate { get; set; }
    public bool IsRecurring { get; set; }
}