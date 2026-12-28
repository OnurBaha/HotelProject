using HotelProject.Application.Common;
using HotelProject.Application.Models;
using HotelProject.Application.Services;
using HotelProject.Domain.Enums;
using HotelProject.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using HotelProject.Domain.Constants;

namespace HotelProject.Tests;

public class RequestServiceTests
{
    private static RequestService CreateService(TestAppDbContext context, TimeProvider? timeProvider = null)
        => new(context, timeProvider ?? TimeProvider.System);

    [Fact]
    public async Task ChangeStatusAsync_ShouldFail_WhenSkippingFromNewToCompleted()
    {
        using var db = new TestDatabase();
        var room = await db.SeedRoomAsync("101");
        var staff = await db.SeedUserAsync("ayse@hotel.local", "Ayşe Demir");
        var request = await db.SeedRequestAsync(room.Id, RequestStatus.New, staff.Id);

        using var context = db.CreateContext();
        var service = CreateService(context);

        var result = await service.ChangeStatusAsync(
            request.Id, RequestStatus.Completed, staff.Id, staff.FullName, isAdmin: false);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorMessages.InvalidStatusTransition, result.ErrorMessage);
    }

    [Fact]
    public async Task ChangeStatusAsync_ShouldFollowValidSequence_WriteCompletedAt_AndRecordHistory()
    {
        using var db = new TestDatabase();
        var room = await db.SeedRoomAsync("101");
        var staff = await db.SeedUserAsync("ayse@hotel.local", "Ayşe Demir");
        var request = await db.SeedRequestAsync(room.Id, RequestStatus.New, staff.Id);

        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 27, 10, 0, 0, TimeSpan.Zero));

        using var context = db.CreateContext();
        var service = CreateService(context, clock);

        var startResult = await service.ChangeStatusAsync(
            request.Id, RequestStatus.InProgress, staff.Id, staff.FullName, isAdmin: false, "Başlandı");
        Assert.True(startResult.Succeeded);

        clock.Advance(TimeSpan.FromMinutes(30));

        var completeResult = await service.ChangeStatusAsync(
            request.Id, RequestStatus.Completed, staff.Id, staff.FullName, isAdmin: false, "Bitti");
        Assert.True(completeResult.Succeeded);

        var updated = await context.ServiceRequests.AsNoTracking().FirstAsync(r => r.Id == request.Id);
        Assert.Equal(RequestStatus.Completed, updated.Status);
        Assert.Equal(clock.GetUtcNow().UtcDateTime, updated.CompletedAt);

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
        var service = CreateService(context);

        var staffAttempt = await service.ChangeStatusAsync(
            request.Id, RequestStatus.Cancelled, staff.Id, staff.FullName, isAdmin: false);
        Assert.False(staffAttempt.Succeeded);
        Assert.Equal(ServiceErrorType.Forbidden, staffAttempt.ErrorType);
        Assert.Equal(ErrorMessages.OnlyAdminCanCancel, staffAttempt.ErrorMessage);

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
        var service = CreateService(context);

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
        Assert.Equal(ErrorMessages.CannotModifyClosedRequest, updateResult.ErrorMessage);

        var cancelResult = await service.ChangeStatusAsync(
            completed.Id, RequestStatus.Cancelled, admin.Id, admin.FullName, isAdmin: true);

        Assert.False(cancelResult.Succeeded);
        Assert.Equal(ErrorMessages.CannotModifyClosedRequest, cancelResult.ErrorMessage);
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
        var service = CreateService(context);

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
        var firstClaim = await CreateService(ctx1).ClaimAsync(request.Id, staff1.Id, staleRowVersion);
        Assert.True(firstClaim.Succeeded);

        using var ctx2 = db.CreateContext();
        var secondClaim = await CreateService(ctx2).ClaimAsync(request.Id, staff2.Id, staleRowVersion);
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
        var conflictResult = await CreateService(ctx3).ClaimAsync(request2.Id, staff2.Id, originalRowVersion);

        Assert.False(conflictResult.Succeeded);
        Assert.Equal(ServiceErrorType.Conflict, conflictResult.ErrorType);
        Assert.Equal(ErrorMessages.ConcurrentClaimConflict, conflictResult.ErrorMessage);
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
        var service = CreateService(context);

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

    [Fact]
    public async Task IsOverdue_ShouldBeTrueOnlyForOpenRequestsPastDueDate()
    {
        using var db = new TestDatabase();
        var room = await db.SeedRoomAsync("101");
        var baseTime = new DateTimeOffset(2026, 12, 27, 12, 0, 0, TimeSpan.Zero);

        var openReq = await db.SeedRequestAsync(room.Id, RequestStatus.New, dueDate: baseTime.AddHours(1).UtcDateTime);
        var closedReq = await db.SeedRequestAsync(room.Id, RequestStatus.Completed, dueDate: baseTime.AddHours(1).UtcDateTime);

        var clock = new FakeTimeProvider(baseTime);
        using var context = db.CreateContext();
        var service = CreateService(context, clock);

        var before = await service.GetPagedAsync(new RequestFilter(), "admin", isAdmin: true);
        Assert.All(before.Items, item => Assert.False(item.IsOverdue));

        clock.Advance(TimeSpan.FromHours(2));
        var after = await service.GetPagedAsync(new RequestFilter(), "admin", isAdmin: true);

        Assert.True(after.Items.Single(i => i.Id == openReq.Id).IsOverdue);
        Assert.False(after.Items.Single(i => i.Id == closedReq.Id).IsOverdue);
    }
    [Fact]
    public async Task AssignAndCreateAdminRequest_ShouldFail_WhenTargetUserIsNotStaff()
    {
        using var db = new TestDatabase();
        var room = await db.SeedRoomAsync("101");
        var admin = await db.SeedUserAsync("admin@hotel.local", "Sistem Yöneticisi", AppRoles.Admin);
        var staff = await db.SeedUserAsync("ayse@hotel.local", "Ayşe Demir", AppRoles.Staff);
        var request = await db.SeedRequestAsync(room.Id, RequestStatus.New);

        using var context = db.CreateContext();
        var service = CreateService(context);

        var assignAdminResult = await service.AssignStaffAsync(request.Id, admin.Id);
        Assert.False(assignAdminResult.Succeeded);
        Assert.Equal(ErrorMessages.AssignedUserMustBeStaff, assignAdminResult.ErrorMessage);

        var createWithAdmin = await service.CreateAdminRequestAsync(new CreateAdminRequestCommand
        {
            RoomId = room.Id,
            Category = RequestCategory.Towel,
            Title = "Havlu",
            Description = "Ekstra havlu",
            Priority = RequestPriority.Normal,
            DueDateUtc = DateTime.UtcNow.AddHours(2),
            AssignedStaffId = admin.Id
        }, admin.Id, admin.FullName);

        Assert.False(createWithAdmin.Succeeded);
        Assert.Equal(ErrorMessages.AssignedUserMustBeStaff, createWithAdmin.ErrorMessage);

        var assignStaffResult = await service.AssignStaffAsync(request.Id, staff.Id);
        Assert.True(assignStaffResult.Succeeded);
    }
}