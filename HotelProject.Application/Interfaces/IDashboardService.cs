using HotelProject.Application.Models;

namespace HotelProject.Application.Interfaces;

public interface IDashboardService
{
    Task<AdminDashboardDto> GetSummaryAsync(CancellationToken ct = default);
}