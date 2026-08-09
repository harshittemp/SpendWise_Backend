using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using SpendWise.API.Services;

namespace SpendWise.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly DashboardService _dashboardService;

    public DashboardController(DashboardService dashboardService)
    {
        _dashboardService = dashboardService;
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

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary()
    {
        var userId = GetUserId();
        var summary = await _dashboardService.GetDashboardSummaryAsync(userId);
        return Ok(summary);
    }

    [HttpGet("monthly-spending/{year}")]
    public async Task<IActionResult> GetMonthlySpending(int year)
    {
        var userId = GetUserId();
        var data = await _dashboardService.GetMonthlySpendingAsync(userId, year);
        return Ok(data);
    }

    [HttpGet("recent-transactions/{limit}")]
    public async Task<IActionResult> GetRecentTransactions(int limit)
    {
        var userId = GetUserId();
        var transactions = await _dashboardService.GetRecentTransactionsAsync(userId, limit);
        return Ok(transactions);
    }
}