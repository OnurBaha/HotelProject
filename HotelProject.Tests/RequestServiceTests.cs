using HotelProject.Application.Common;
using HotelProject.Application.Models;
using HotelProject.Application.Services;
using HotelProject.Domain.Enums;
using HotelProject.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace HotelProject.Tests;

public class RequestServiceTests
{
    [Fact]
    public async Task ChangeStatusAsync_ShouldFail_WhenSkippingFromNewToCompleted()
    {
        using var db = new TestDatabase();
        var room = await db.SeedRoomAsync("101");
        var staff = await db.SeedUserAsync("ayse@hotel.local", "Ayşe Demir");
        var request = await db.SeedRequestAsync(room.Id, RequestStatus.New, staff.Id);

        using var context = db.CreateContext();
        var service = new RequestService(context);

        var result = await service.ChangeStatusAsync(
            request.Id,
            RequestStatus.Completed,
            staff.Id,
            staff.FullName,
            isAdmin: false);

        Assert.False(result.Succeeded);
        Assert.Contains("adım atlanamaz", result.ErrorMessage);
    }

    [Fact]
    public async Task ChangeStatusAsync_ShouldFollowValidSequence_WriteCompletedAt_AndRecordHistory()
    {
        using var db = new TestDatabase();
        var room = await db.SeedRoomAsync("101");
        var staff = await db.SeedUserAsync("ayse@hotel.local", "Ayşe Demir");
        var request = await db.SeedRequestAsync(room.Id, RequestStatus.New, staff.Id);

        using var context = db.CreateContext();
        var service = new RequestService(context);

        var startResult = await service.ChangeStatusAsync(
            request.Id, RequestStatus.InProgress, staff.Id, staff.FullName, isAdmin: false, "Başlandı");
        Assert.True(startResult.Succeeded);

        var completeResult = await service.ChangeStatusAsync(
            request.Id, RequestStatus.Completed, staff.Id, staff.FullName, isAdmin: false, "Bitti");
        Assert.True(completeResult.Succeeded);

        var updated = await context.ServiceRequests.AsNoTracking().FirstAsync(r => r.Id == request.Id);
        Assert.Equal(RequestStatus.Completed, updated.Status);
        Assert.NotNull(updated.CompletedAt);

        var histories = await context.RequestStatusHistories
            .AsNoTracking()
            .Where(h => h.ServiceRequestId == request.Id)
            .OrderBy(h => h.Id)
            .ToListAsync();

        Assert.Equal(2, histories.Count);
        Assert.Equal(RequestStatus.New, histories[0].FromStatus);
        Assert.Equal(RequestStatus.InProgress, histories[0].ToStatus);
        Assert.Equal(staff.FullName, histories[0].ChangedByDisplayName);
        Assert.Equal(RequestStatus.InProgress, histories[1].FromStatus);
        Assert.Equal(RequestStatus.Completed, histories[1].ToStatus);
    }

    [Fact]
    public async Task ChangeStatusAsync_ShouldForbidStaffFromCancelling_AndAllowAdmin()
    {
        using var db = new TestDatabase();
        var room = await db.SeedRoomAsync("101");
        var admin = await db.SeedUserAsync("admin@hotel.local", "Sistem Yöneticisi");
        var staff = await db.SeedUserAsync("ayse@hotel.local", "Ayşe Demir");
        var request = await db.SeedRequestAsync(room.Id, RequestStatus.InProgress, staff.Id);

        using var context = db.CreateContext();
        var service = new RequestService(context);

        var staffAttempt = await service.ChangeStatusAsync(
            request.Id, RequestStatus.Cancelled, staff.Id, staff.FullName, isAdmin: false);
        Assert.False(staffAttempt.Succeeded);
        Assert.Equal(ServiceErrorType.Forbidden, staffAttempt.ErrorType);

        var adminAttempt = await service.ChangeStatusAsync(
            request.Id, RequestStatus.Cancelled, admin.Id, admin.FullName, isAdmin: true, "Misafir vazgeçti");
        Assert.True(adminAttempt.Succeeded);
    }

    [Fact]
    public async Task CompletedOrCancelledRequest_ShouldNotBeModifiable()
    {
        using var db = new TestDatabase();
        var room = await db.SeedRoomAsync("101");
        var admin = await db.SeedUserAsync("admin@hotel.local", "Sistem Yöneticisi");
        var completed = await db.SeedRequestAsync(room.Id, RequestStatus.Completed);

        using var context = db.CreateContext();
        var service = new RequestService(context);

        var updateResult = await service.UpdateAdminRequestAsync(new UpdateAdminRequestCommand
        {
            Id = completed.Id,
            RoomId = room.Id,
            Category = RequestCategory.Cleaning,
            Title = "Değiştirilmeye çalışılan başlık",
            Description = "Açıklama",
            Priority = RequestPriority.High,
            DueDateUtc = DateTime.UtcNow.AddHours(3)
        });

        Assert.False(updateResult.Succeeded);
        Assert.Contains("değiştirilemez", updateResult.ErrorMessage);

        var cancelResult = await service.ChangeStatusAsync(
            completed.Id, RequestStatus.Cancelled, admin.Id, admin.FullName, isAdmin: true);

        Assert.False(cancelResult.Succeeded);
        Assert.Contains("değiştirilemez", cancelResult.ErrorMessage);
    }

    [Fact]
    public async Task Staff_ShouldReceiveForbidden_WhenAccessingAnotherStaffsRequest()
    {
        using var db = new TestDatabase();
        var room = await db.SeedRoomAsync("101");
        var staff1 = await db.SeedUserAsync("ayse@hotel.local", "Ayşe Demir");
        var staff2 = await db.SeedUserAsync("mehmet@hotel.local", "Mehmet Kaya");
        var request = await db.SeedRequestAsync(room.Id, RequestStatus.InProgress, staff1.Id);

        using var context = db.CreateContext();
        var service = new RequestService(context);

        var detailResult = await service.GetDetailAsync(request.Id, staff2.Id, isAdmin: false);
        Assert.False(detailResult.Succeeded);
        Assert.Equal(ServiceErrorType.Forbidden, detailResult.ErrorType);

        var statusResult = await service.ChangeStatusAsync(
            request.Id, RequestStatus.Completed, staff2.Id, staff2.FullName, isAdmin: false);
        Assert.False(statusResult.Succeeded);
        Assert.Equal(ServiceErrorType.Forbidden, statusResult.ErrorType);
    }

    [Fact]
    public async Task ClaimAsync_ShouldAllowOnlyOneStaff_OnConcurrentAttempts()
    {
        using var db = new TestDatabase();
        var room = await db.SeedRoomAsync("101");
        var staff1 = await db.SeedUserAsync("ayse@hotel.local", "Ayşe Demir");
        var staff2 = await db.SeedUserAsync("mehmet@hotel.local", "Mehmet Kaya");
        var request = await db.SeedRequestAsync(room.Id, RequestStatus.New, assignedStaffId: null);

        var staleRowVersion = request.RowVersion;

        using var ctx1 = db.CreateContext();
        var service1 = new RequestService(ctx1);
        var firstClaim = await service1.ClaimAsync(request.Id, staff1.Id, staleRowVersion);
        Assert.True(firstClaim.Succeeded);

        using var ctx2 = db.CreateContext();
        var service2 = new RequestService(ctx2);
        var secondClaim = await service2.ClaimAsync(request.Id, staff2.Id, staleRowVersion);
        Assert.False(secondClaim.Succeeded);
        Assert.Equal(ServiceErrorType.Conflict, secondClaim.ErrorType);

        var request2 = await db.SeedRequestAsync(room.Id, RequestStatus.New, assignedStaffId: null);
        var originalRowVersion = request2.RowVersion;

        using (var raceCtx = db.CreateContext())
        {
            var r = await raceCtx.ServiceRequests.FirstAsync(x => x.Id == request2.Id);
            r.Title = "Eşzamanlı güncelleme"; 
            await raceCtx.SaveChangesAsync();
        }


        using var ctx3 = db.CreateContext();
        var service3 = new RequestService(ctx3);
        var conflictResult = await service3.ClaimAsync(request2.Id, staff2.Id, originalRowVersion);

        Assert.False(conflictResult.Succeeded);
        Assert.Equal(ServiceErrorType.Conflict, conflictResult.ErrorType);
        Assert.Contains("başka bir personel", conflictResult.ErrorMessage);
    }

    [Fact]
    public async Task GetPagedAsync_ShouldFilterByStatusCategoryRoom_AndPaginate()
    {
        using var db = new TestDatabase();
        var room101 = await db.SeedRoomAsync("101");
        var room102 = await db.SeedRoomAsync("102");
        var staff1 = await db.SeedUserAsync("ayse@hotel.local", "Ayşe Demir");
        var staff2 = await db.SeedUserAsync("mehmet@hotel.local", "Mehmet Kaya");

        await db.SeedRequestAsync(room101.Id, RequestStatus.New, null, RequestCategory.Towel);
        await db.SeedRequestAsync(room101.Id, RequestStatus.New, staff1.Id, RequestCategory.Towel);
        await db.SeedRequestAsync(room101.Id, RequestStatus.New, staff2.Id, RequestCategory.Towel); 
        await db.SeedRequestAsync(room102.Id, RequestStatus.InProgress, staff1.Id, RequestCategory.Cleaning);

        using var context = db.CreateContext();
        var service = new RequestService(context);

        var result = await service.GetPagedAsync(
            new RequestFilter
            {
                Status = RequestStatus.New,
                Category = RequestCategory.Towel,
                RoomId = room101.Id,
                Page = 1,
                PageSize = 1
            },
            currentUserId: staff1.Id,
            isAdmin: false);

        Assert.Equal(2, result.TotalCount);  
        Assert.Equal(2, result.TotalPages);
        Assert.Single(result.Items);          
        Assert.True(result.HasNextPage);
    }
}
