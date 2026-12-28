using HotelProject.Domain.Enums;

namespace HotelProject.Application.Models;

public class AdminDashboardDto
{
    public int OpenRequestCount { get; set; }
    public int OverdueRequestCount { get; set; }
    public int UnassignedOpenCount { get; set; }
    public int CompletedRequestCount { get; set; }
    public List<CategoryCompletionStatDto> CategoryStats { get; set; } = [];
}

public class CategoryCompletionStatDto
{
    public RequestCategory Category { get; set; }
    public int OpenCount { get; set; }
    public int CompletedCount { get; set; }
    public double? AverageCompletionMinutes { get; set; }
}