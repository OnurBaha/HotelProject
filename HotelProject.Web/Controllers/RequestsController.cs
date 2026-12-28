using HotelProject.Application.Common;
using HotelProject.Application.Interfaces;
using HotelProject.Application.Models;
using HotelProject.Domain.Constants;
using HotelProject.Domain.Entities;
using HotelProject.Domain.Enums;
using HotelProject.Web.Extensions;
using HotelProject.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HotelProject.Web.Controllers;

[Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Staff}")]
public class RequestsController : BaseController
{
    private const int DefaultPageSize = 5;

    private readonly IRequestService _requestService;
    private readonly IRoomService _roomService;
    private readonly UserManager<AppUser> _userManager;

    public RequestsController(
        IRequestService requestService,
        IRoomService roomService,
        UserManager<AppUser> userManager)
    {
        _requestService = requestService;
        _roomService = roomService;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        RequestStatus? status,
        RequestCategory? category,
        int? roomId,
        int page = 1,
        CancellationToken ct = default)
    {
        var filter = new RequestFilter
        {
            Status = status,
            Category = category,
            RoomId = roomId,
            Page = page,
            PageSize = DefaultPageSize
        };

        var paged = await _requestService.GetPagedAsync(filter, CurrentUserId, IsAdmin, ct);

        var model = new RequestListViewModel
        {
            Status = status,
            Category = category,
            RoomId = roomId,
            IsAdmin = IsAdmin,
            CurrentUserId = CurrentUserId,
            RoomOptions = await GetRoomOptionsAsync(ct),
            PagedRequests = new PagedResult<RequestListItemViewModel>
            {
                Page = paged.Page,
                PageSize = paged.PageSize,
                TotalCount = paged.TotalCount,
                Items = paged.Items.Select(r => new RequestListItemViewModel
                {
                    Id = r.Id,
                    RoomNumber = r.RoomNumber,
                    Category = r.Category,
                    Title = r.Title,
                    Priority = r.Priority,
                    Status = r.Status,
                    AssignedStaffId = r.AssignedStaffId,
                    AssignedStaffName = r.AssignedStaffName,
                    CreatedAt = r.CreatedAt,
                    DueDate = r.DueDate,
                    CompletedAt = r.CompletedAt,
                    IsOverdue = r.IsOverdue,
                    RowVersionBase64 = Convert.ToBase64String(r.RowVersion)
                }).ToList()
            }
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var result = await _requestService.GetDetailAsync(id, CurrentUserId, IsAdmin, ct);
        var failure = HandleFailureResult(result, nameof(Index));
        if (failure is not null)
            return failure;

        var dto = result.Data!;
        var model = new RequestDetailViewModel
        {
            Id = dto.Id,
            RoomId = dto.RoomId,
            RoomNumber = dto.RoomNumber,
            Category = dto.Category,
            Title = dto.Title,
            Description = dto.Description,
            Priority = dto.Priority,
            Status = dto.Status,
            AssignedStaffId = dto.AssignedStaffId,
            AssignedStaffName = dto.AssignedStaffName,
            CreatedAt = dto.CreatedAt,
            DueDate = dto.DueDate,
            CompletedAt = dto.CompletedAt,
            IsOverdue = dto.IsOverdue,
            RowVersionBase64 = Convert.ToBase64String(dto.RowVersion),
            IsAdmin = IsAdmin,
            CurrentUserId = CurrentUserId,
            StaffOptions = IsAdmin ? await GetStaffOptionsAsync(dto.AssignedStaffId) : [],
            StatusHistories = dto.StatusHistories.Select(h => new RequestStatusHistoryViewModel
            {
                FromStatus = h.FromStatus,
                ToStatus = h.ToStatus,
                ChangedByDisplayName = h.ChangedByDisplayName,
                ChangedAt = h.ChangedAt,
                Note = h.Note
            }).ToList()
        };

        return View(model);
    }

    [HttpGet]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Create(CancellationToken ct)
    {
        var defaultDue = DateTime.Now.AddHours(4);
        var model = new CreateRequestViewModel
        {
            DueDateLocal = new DateTime(defaultDue.Year, defaultDue.Month, defaultDue.Day, defaultDue.Hour, defaultDue.Minute, 0),
            RoomOptions = await GetRoomOptionsAsync(ct),
            StaffOptions = await GetStaffOptionsAsync()
        };

        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateRequestViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            model.RoomOptions = await GetRoomOptionsAsync(ct);
            model.StaffOptions = await GetStaffOptionsAsync(model.AssignedStaffId);
            return View(model);
        }

        var adminName = await GetCurrentUserDisplayNameAsync(_userManager);
        var result = await _requestService.CreateAdminRequestAsync(new CreateAdminRequestCommand
        {
            RoomId = model.RoomId,
            Category = model.Category,
            Title = model.Title,
            Description = model.Description,
            Priority = model.Priority,
            DueDateUtc = model.DueDateLocal.LocalInputToUtc(),
            AssignedStaffId = model.AssignedStaffId
        }, CurrentUserId, adminName, ct);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Talep oluşturulamadı.");
            model.RoomOptions = await GetRoomOptionsAsync(ct);
            model.StaffOptions = await GetStaffOptionsAsync(model.AssignedStaffId);
            return View(model);
        }

        TempData["Success"] = "Talep başarıyla oluşturuldu.";
        return RedirectToAction(nameof(Details), new { id = result.Data });
    }

    [HttpGet]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var result = await _requestService.GetDetailAsync(id, CurrentUserId, isAdmin: true, ct);
        var failure = HandleFailureResult(result, nameof(Index));
        if (failure is not null)
            return failure;

        var dto = result.Data!;
        if (dto.Status is RequestStatus.Completed or RequestStatus.Cancelled)
        {
            TempData["Error"] = ErrorMessages.CannotModifyClosedRequest;
            return RedirectToAction(nameof(Details), new { id });
        }

        var localDue = dto.DueDate.AsUtcToLocal();
        var model = new EditRequestViewModel
        {
            Id = dto.Id,
            RoomId = dto.RoomId,
            Category = dto.Category,
            Title = dto.Title,
            Description = dto.Description,
            Priority = dto.Priority,
            DueDateLocal = new DateTime(localDue.Year, localDue.Month, localDue.Day, localDue.Hour, localDue.Minute, 0),
            RoomOptions = await GetRoomOptionsAsync(ct)
        };

        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditRequestViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            model.RoomOptions = await GetRoomOptionsAsync(ct);
            return View(model);
        }

        var result = await _requestService.UpdateAdminRequestAsync(new UpdateAdminRequestCommand
        {
            Id = model.Id,
            RoomId = model.RoomId,
            Category = model.Category,
            Title = model.Title,
            Description = model.Description,
            Priority = model.Priority,
            DueDateUtc = model.DueDateLocal.LocalInputToUtc()
        }, ct);

        if (!result.Succeeded)
        {
            if (result.ErrorType == ServiceErrorType.NotFound)
                return NotFound();

            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Talep güncellenemedi.");
            model.RoomOptions = await GetRoomOptionsAsync(ct);
            return View(model);
        }

        TempData["Success"] = "Talep güncellendi.";
        return RedirectToAction(nameof(Details), new { id = model.Id });
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Assign(int id, string staffUserId, CancellationToken ct)
    {
        var result = await _requestService.AssignStaffAsync(id, staffUserId, ct);
        var failure = HandleFailureResult(result, nameof(Details), new { id });
        if (failure is not null)
            return failure;

        TempData["Success"] = "Talep personele atandı.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.Staff)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Claim(int id, string? rowVersion, string? returnTo, CancellationToken ct)
    {
        byte[]? expectedRowVersion = null;
        if (!string.IsNullOrWhiteSpace(rowVersion))
        {
            try { expectedRowVersion = Convert.FromBase64String(rowVersion); }
            catch (FormatException) { expectedRowVersion = null; }
        }

        var result = await _requestService.ClaimAsync(id, CurrentUserId, expectedRowVersion, ct);
        if (!result.Succeeded)
        {
            return returnTo == nameof(Index)
                ? HandleFailureResult(result, nameof(Index))!
                : HandleFailureResult(result, nameof(Details), new { id })!;
        }

        TempData["Success"] = "Talebi başarıyla üzerinize aldınız.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int id, RequestStatus newStatus, string? note, CancellationToken ct)
    {
        var actorName = await GetCurrentUserDisplayNameAsync(_userManager);
        var result = await _requestService.ChangeStatusAsync(
            id, newStatus, CurrentUserId, actorName, IsAdmin, note, ct);

        var failure = HandleFailureResult(result, nameof(Details), new { id });
        if (failure is not null)
            return failure;

        TempData["Success"] = $"Talep durumu '{newStatus.GetDisplayName()}' olarak güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<List<SelectListItem>> GetRoomOptionsAsync(CancellationToken ct)
    {
        var rooms = await _roomService.GetAllAsync(ct);
        return rooms.Select(r => new SelectListItem
        {
            Value = r.Id.ToString(),
            Text = $"Oda {r.RoomNumber} ({r.Floor}. Kat)"
        }).ToList();
    }

    private async Task<List<SelectListItem>> GetStaffOptionsAsync(string? selectedId = null)
    {
        var staffUsers = await _userManager.GetUsersInRoleAsync(AppRoles.Staff);
        return staffUsers
            .OrderBy(u => u.FullName)
            .Select(u => new SelectListItem
            {
                Value = u.Id,
                Text = $"{u.FullName} ({u.Email})",
                Selected = u.Id == selectedId
            }).ToList();
    }
}