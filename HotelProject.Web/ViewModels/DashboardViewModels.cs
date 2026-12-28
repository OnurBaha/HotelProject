using HotelProject.Domain.Enums;

namespace HotelProject.Web.ViewModels;

public class AdminDashboardViewModel
{
    public int OpenRequestCount { get; set; }
    public int OverdueRequestCount { get; set; }
    public int UnassignedOpenCount { get; set; }
    public int CompletedRequestCount { get; set; }
    public List<CategoryStatViewModel> CategoryStats { get; set; } = [];
}

public class CategoryStatViewModel
{
    public RequestCategory Category { get; set; }
    public int OpenCount { get; set; }
    public int CompletedCount { get; set; }
    public double? AverageCompletionMinutes { get; set; }

    public string FormattedAverageDuration
    {
        get
        {
            if (!AverageCompletionMinutes.HasValue)
                return "-";

            var totalMinutes = (int)Math.Round(AverageCompletionMinutes.Value);
            if (totalMinutes < 60)
                return $"{totalMinutes} dk";

            var hours = totalMinutes / 60;
            var minutes = totalMinutes % 60;
            return minutes == 0 ? $"{hours} sa" : $"{hours} sa {minutes} dk";
        }
    }
}