using HotelProject.Application.Services;
using HotelProject.Domain.Entities;
using HotelProject.Domain.Enums;
using HotelProject.Tests.Helpers;

namespace HotelProject.Tests;

public class DashboardServiceTests
{
    [Fact]
    public async Task GetSummaryAsync_ShouldReturnOpenOverdueAndAverageCompletionPerCategory()
    {
        using var db = new TestDatabase();
        var room = await db.SeedRoomAsync("101");
        var now = new DateTimeOffset(2026, 12, 28, 12, 0, 0, TimeSpan.Zero);
        var clock = new FakeTimeProvider(now);

        using (var seedCtx = db.CreateContext())
        {
            seedCtx.ServiceRequests.AddRange(
                // Açık ve zamanında
                new ServiceRequest
                {
                    RoomId = room.Id,
                    Category = RequestCategory.Towel,
                    Title = "Açık talep",
                    Description = "Detay",
                    Status = RequestStatus.New,
                    CreatedAt = now.AddHours(-1).UtcDateTime,
                    DueDate = now.AddHours(2).UtcDateTime
                },
                // Açık ve gecikmiş
                new ServiceRequest
                {
                    RoomId = room.Id,
                    Category = RequestCategory.Maintenance,
                    Title = "Gecikmiş talep",
                    Description = "Detay",
                    Status = RequestStatus.InProgress,
                    CreatedAt = now.AddHours(-5).UtcDateTime,
                    DueDate = now.AddHours(-1).UtcDateTime
                },
                // Tamamlanmış #1: 30 dakika sürmüş
                new ServiceRequest
                {
                    RoomId = room.Id,
                    Category = RequestCategory.Towel,
                    Title = "Tamamlanan 1",
                    Description = "Detay",
                    Status = RequestStatus.Completed,
                    CreatedAt = now.AddHours(-3).UtcDateTime,
                    DueDate = now.AddHours(-1).UtcDateTime,
                    CompletedAt = now.AddHours(-3).AddMinutes(30).UtcDateTime
                },
                // Tamamlanmış #2: 90 dakika sürmüş -> Towel ortalaması = 60 dk olmalı
                new ServiceRequest
                {
                    RoomId = room.Id,
                    Category = RequestCategory.Towel,
                    Title = "Tamamlanan 2",
                    Description = "Detay",
                    Status = RequestStatus.Completed,
                    CreatedAt = now.AddHours(-4).UtcDateTime,
                    DueDate = now.AddHours(-1).UtcDateTime,
                    CompletedAt = now.AddHours(-4).AddMinutes(90).UtcDateTime
                });

            await seedCtx.SaveChangesAsync();
        }

        using var context = db.CreateContext();
        var service = new DashboardService(context, clock);

        var summary = await service.GetSummaryAsync();

        Assert.Equal(2, summary.OpenRequestCount);
        Assert.Equal(1, summary.OverdueRequestCount);
        Assert.Equal(2, summary.CompletedRequestCount);

        var towelStat = summary.CategoryStats.Single(c => c.Category == RequestCategory.Towel);
        Assert.Equal(1, towelStat.OpenCount);
        Assert.Equal(2, towelStat.CompletedCount);
        Assert.Equal(60.0, towelStat.AverageCompletionMinutes);
    }
}