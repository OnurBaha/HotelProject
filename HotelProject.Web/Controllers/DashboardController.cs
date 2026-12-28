using HotelProject.Application.Interfaces;
using HotelProject.Domain.Constants;
using HotelProject.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelProject.Web.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class DashboardController : Controller
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var dto = await _dashboardService.GetSummaryAsync(ct);

        var model = new AdminDashboardViewModel
        {
            OpenRequestCount = dto.OpenRequestCount,
            OverdueRequestCount = dto.OverdueRequestCount,
            UnassignedOpenCount = dto.UnassignedOpenCount,
            CompletedRequestCount = dto.CompletedRequestCount,
            CategoryStats = dto.CategoryStats.Select(c => new CategoryStatViewModel
            {
                Category = c.Category,
                OpenCount = c.OpenCount,
                CompletedCount = c.CompletedCount,
                AverageCompletionMinutes = c.AverageCompletionMinutes
            }).ToList()
        };

        return View(model);
    }
}