using HotelProject.Application.Models;
using HotelProject.Application.Services;
using HotelProject.Domain.Enums;
using HotelProject.Tests.Helpers;
using System;
using System.Collections.Generic;
using System.Text;

namespace HotelProject.Tests;

public class RoomServiceTests
{
    [Fact]
    public async Task CreateAsync_ShouldFail_WhenRoomNumberAlreadyExists()
    {
        using var db = new TestDatabase();
        await db.SeedRoomAsync("101", 1);

        using var context = db.CreateContext();
        var service = new RoomService(context);

        var result = await service.CreateAsync(new CreateRoomCommand { RoomNumber = "101", Floor = 1 });

        Assert.False(result.Succeeded);
        Assert.Contains("zaten mevcut", result.ErrorMessage);
    }

    [Fact]
    public async Task DeleteAsync_ShouldFail_WhenRoomHasOpenRequest()
    {
        using var db = new TestDatabase();
        var room = await db.SeedRoomAsync("101");
        await db.SeedRequestAsync(room.Id, RequestStatus.New);

        using var context = db.CreateContext();
        var service = new RoomService(context);

        var result = await service.DeleteAsync(room.Id);

        Assert.False(result.Succeeded);
        Assert.Contains("Açık talebi olan oda silinemez", result.ErrorMessage);
    }

    [Fact]
    public async Task DeleteAsync_ShouldSucceed_WhenRoomOnlyHasClosedRequests()
    {
        using var db = new TestDatabase();
        var room = await db.SeedRoomAsync("202");
        await db.SeedRequestAsync(room.Id, RequestStatus.Completed);

        using var context = db.CreateContext();
        var service = new RoomService(context);

        var result = await service.DeleteAsync(room.Id);

        Assert.True(result.Succeeded);
    }
}