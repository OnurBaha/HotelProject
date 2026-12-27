using HotelProject.Application.Common;
using HotelProject.Application.Models;
using HotelProject.Application.Services;
using HotelProject.Domain.Enums;
using HotelProject.Tests.Helpers;
using Microsoft.EntityFrameworkCore;

namespace HotelProject.Tests;

public class GuestRequestServiceTests
{
    [Fact]
    public async Task GetPortalByTokenAsync_ShouldReturnOnlyOpenRequestsOfThatRoom()
    {
        using var db = new TestDatabase();
        var room101 = await db.SeedRoomAsync("101");
        var room102 = await db.SeedRoomAsync("102");

        await db.SeedRequestAsync(room101.Id, RequestStatus.New);
        await db.SeedRequestAsync(room101.Id, RequestStatus.InProgress);
        await db.SeedRequestAsync(room101.Id, RequestStatus.Completed); // görünmemeli
        await db.SeedRequestAsync(room102.Id, RequestStatus.New);       // başka oda, görünmemeli

        using var context = db.CreateContext();
        var service = new GuestRequestService(context, TimeProvider.System);

        var result = await service.GetPortalByTokenAsync(room101.AccessToken);

        Assert.True(result.Succeeded);
        Assert.Equal("101", result.Data!.RoomNumber);
        Assert.Equal(2, result.Data.OpenRequests.Count);
        Assert.All(result.Data.OpenRequests, r =>
            Assert.True(r.Status is RequestStatus.New or RequestStatus.InProgress));

        var invalid = await service.GetPortalByTokenAsync("gecersiz-token");
        Assert.False(invalid.Succeeded);
        Assert.Equal(ServiceErrorType.NotFound, invalid.ErrorType);
    }

    [Fact]
    public async Task CreateRequestAsync_ShouldCreateNewRequestWithInitialHistory()
    {
        using var db = new TestDatabase();
        var room = await db.SeedRoomAsync("101");
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 27, 14, 0, 0, TimeSpan.Zero));

        using var context = db.CreateContext();
        var service = new GuestRequestService(context, clock);

        var result = await service.CreateRequestAsync(new CreateGuestRequestCommand
        {
            AccessToken = room.AccessToken,
            Category = RequestCategory.Towel,
            Title = "Havlu talebi",
            Description = "2 adet temiz havlu rica ediyorum.",
            Priority = RequestPriority.Urgent
        });

        Assert.True(result.Succeeded);

        var saved = await context.ServiceRequests
            .Include(r => r.StatusHistories)
            .FirstAsync(r => r.Id == result.Data);

        Assert.Equal(RequestStatus.New, saved.Status);
        Assert.Equal(clock.GetUtcNow().UtcDateTime.AddHours(1), saved.DueDate); // Acil = +1 saat SLA
        Assert.Single(saved.StatusHistories);
        Assert.Null(saved.StatusHistories.First().FromStatus);
        Assert.Equal(RequestStatus.New, saved.StatusHistories.First().ToStatus);
    }
}