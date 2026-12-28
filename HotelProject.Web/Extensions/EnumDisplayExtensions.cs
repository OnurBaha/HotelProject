using System.ComponentModel.DataAnnotations;
using System.Reflection;
using HotelProject.Domain.Enums;

namespace HotelProject.Web.Extensions;

public static class EnumDisplayExtensions
{
    public static string GetDisplayName(this Enum value)
    {
        var field = value.GetType().GetField(value.ToString());
        var display = field?.GetCustomAttribute<DisplayAttribute>();
        return display?.Name ?? value.ToString();
    }

    public static string GetBadgeClass(this RequestStatus status) => status switch
    {
        RequestStatus.New => "bg-primary",
        RequestStatus.InProgress => "bg-warning text-dark",
        RequestStatus.Completed => "bg-success",
        RequestStatus.Cancelled => "bg-secondary",
        _ => "bg-dark"
    };

    public static string GetBadgeClass(this RequestPriority priority) => priority switch
    {
        RequestPriority.Low => "bg-secondary",
        RequestPriority.Normal => "bg-info text-dark",
        RequestPriority.High => "bg-warning text-dark",
        RequestPriority.Urgent => "bg-danger",
        _ => "bg-secondary"
    };
}