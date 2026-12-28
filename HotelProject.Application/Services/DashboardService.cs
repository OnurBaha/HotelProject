using HotelProject.Application.Extensions;
using HotelProject.Application.Interfaces;
using HotelProject.Application.Models;
using HotelProject.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HotelProject.Application.Services;

public class DashboardService : IDashboardService
{
    private readonly IAppDbContext _context;
    private readonly TimeProvider _timeProvider;

    public DashboardService(IAppDbContext context, TimeProvider timeProvider)
    {
        _context = context;
        _timeProvider = timeProvider;
    }

    public async Task<AdminDashboardDto> GetSummaryAsync(CancellationToken ct = default)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        var openQuery = _context.ServiceRequests.AsNoTracking().WhereOpen();

        var openCount = await openQuery.CountAsync(ct);
        var overdueCount = await openQuery.CountAsync(r => r.DueDate < now, ct);
        var unassignedOpenCount = await openQuery.CountAsync(r => r.AssignedStaffId == null, ct);

        var completedDurations = await _context.ServiceRequests
            .AsNoTracking()
            .Where(r => r.Status == RequestStatus.Completed && r.CompletedAt != null)
            .Select(r => new
            {
                r.Category,
                r.CreatedAt,
                CompletedAt = r.CompletedAt!.Value
            })
            .ToListAsync(ct);

        var openByCategory = await openQuery
            .GroupBy(r => r.Category)
            .Select(g => new { Category = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Category, x => x.Count, ct);

        var completedByCategory = completedDurations
            .GroupBy(x => x.Category)
            .ToDictionary(
                g => g.Key,
                g => new
                {
                    Count = g.Count(),
                    AvgMinutes = g.Average(x => Math.Max(0, (x.CompletedAt - x.CreatedAt).TotalMinutes))
                });

        var categoryStats = Enum.GetValues<RequestCategory>()
            .Select(cat => new CategoryCompletionStatDto
            {
                Category = cat,
                OpenCount = openByCategory.GetValueOrDefault(cat, 0),
                CompletedCount = completedByCategory.TryGetValue(cat, out var stat) ? stat.Count : 0,
                AverageCompletionMinutes = completedByCategory.TryGetValue(cat, out var avg)
                    ? Math.Round(avg.AvgMinutes, 1)
                    : null
            })
            .ToList();

        return new AdminDashboardDto
        {
            OpenRequestCount = openCount,
            OverdueRequestCount = overdueCount,
            UnassignedOpenCount = unassignedOpenCount,
            CompletedRequestCount = completedDurations.Count,
            CategoryStats = categoryStats
        };
    }
}