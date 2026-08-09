using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using SpendWise.API.Services;

namespace SpendWise.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class BudgetController : ControllerBase
{
    private readonly BudgetService _budgetService;

    public BudgetController(BudgetService budgetService)
    {
        _budgetService = budgetService;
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
    public async Task<IActionResult> GetBudgets()
    {
        var userId = GetUserId();
        var budgets = await _budgetService.GetBudgetsAsync(userId);
        return Ok(budgets);
    }

    // Fix: Change route to match the request
    [HttpGet("month/{year}/{month}")]  // This matches /api/Budget/month/2026/8
    public async Task<IActionResult> GetBudgetsByMonth(int year, int month)
    {
        var userId = GetUserId();
        var budgets = await _budgetService.GetBudgetsByMonthAsync(userId, month, year);
        return Ok(budgets);
    }

    [HttpPost]
    public async Task<IActionResult> CreateBudget([FromBody] CreateBudgetRequest request)
    {
        var userId = GetUserId();

        if (request.Amount <= 0)
        {
            return BadRequest(new { message = "Budget limit must be greater than 0." });
        }

        try
        {
            var budget = await _budgetService.CreateBudgetAsync(
                userId,
                request.CategoryId,
                request.Amount,
                request.Month,
                request.Year);

            return CreatedAtAction(nameof(GetBudgetsByMonth),
                new { year = budget.Year, month = budget.Month }, budget);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateBudget(int id, [FromBody] UpdateBudgetRequest request)
    {
        var userId = GetUserId();

        if (request.Amount <= 0)
        {
            return BadRequest(new { message = "Budget limit must be greater than 0." });
        }

        var budget = await _budgetService.UpdateBudgetAsync(userId, id, request.Amount);

        if (budget == null)
        {
            return NotFound(new { message = "Budget not found." });
        }

        return Ok(budget);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteBudget(int id)
    {
        var userId = GetUserId();
        var deleted = await _budgetService.DeleteBudgetAsync(userId, id);

        if (!deleted)
        {
            return NotFound(new { message = "Budget not found." });
        }

        return NoContent();
    }

    [HttpGet("utilization")]
    public async Task<IActionResult> GetBudgetUtilization()
    {
        var userId = GetUserId();
        var utilization = await _budgetService.GetBudgetUtilizationAsync(userId);
        return Ok(utilization);
    }

    [HttpGet("alerts")]
    public async Task<IActionResult> GetBudgetAlerts()
    {
        var userId = GetUserId();
        var alerts = await _budgetService.GetBudgetAlertsAsync(userId);
        return Ok(alerts);
    }
}

public class CreateBudgetRequest
{
    public int CategoryId { get; set; }
    public decimal Amount { get; set; }
    public int Month { get; set; }
    public int Year { get; set; }
}

public class UpdateBudgetRequest
{
    public decimal Amount { get; set; }
}