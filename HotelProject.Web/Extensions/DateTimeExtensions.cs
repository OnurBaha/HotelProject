namespace HotelProject.Web.Extensions;

public static class DateTimeExtensions
{
    public static DateTime AsUtcToLocal(this DateTime utcDateTime)
        => DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc).ToLocalTime();

    public static string ToLocalFormatted(this DateTime utcDateTime)
        => utcDateTime.AsUtcToLocal().ToString("dd.MM.yyyy HH:mm");

    public static DateTime LocalInputToUtc(this DateTime localDateTime)
        => DateTime.SpecifyKind(localDateTime, DateTimeKind.Local).ToUniversalTime();
}