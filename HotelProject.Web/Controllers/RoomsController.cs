using HotelProject.Application.Common;
using HotelProject.Application.Interfaces;
using HotelProject.Application.Models;
using HotelProject.Domain.Constants;
using HotelProject.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelProject.Web.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class RoomsController : BaseController
{
    private readonly IRoomService _roomService;

    public RoomsController(IRoomService roomService)
    {
        _roomService = roomService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var rooms = await _roomService.GetAllAsync(ct);

        var model = rooms.Select(r => new RoomListItemViewModel
        {
            Id = r.Id,
            RoomNumber = r.RoomNumber,
            Floor = r.Floor,
            AccessToken = r.AccessToken,
            GuestUrl = Url.Action("Portal", "Guest", new { token = r.AccessToken }, Request.Scheme) ?? string.Empty,
            OpenRequestCount = r.OpenRequestCount,
            TotalRequestCount = r.TotalRequestCount,
            CreatedAt = r.CreatedAt
        }).ToList();

        return View(model);
    }

    [HttpGet]
    public IActionResult Create() => View(new CreateRoomViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateRoomViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _roomService.CreateAsync(new CreateRoomCommand
        {
            RoomNumber = model.RoomNumber,
            Floor = model.Floor
        }, ct);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Oda oluşturulamadı.");
            return View(model);
        }

        TempData["Success"] = $"Oda {result.Data!.RoomNumber} başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var room = await _roomService.GetByIdAsync(id, ct);
        if (room is null)
            return NotFound();

        return View(new EditRoomViewModel
        {
            Id = room.Id,
            RoomNumber = room.RoomNumber,
            Floor = room.Floor
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditRoomViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _roomService.UpdateAsync(new UpdateRoomCommand
        {
            Id = model.Id,
            RoomNumber = model.RoomNumber,
            Floor = model.Floor
        }, ct);

        if (!result.Succeeded)
        {
            if (result.ErrorType == ServiceErrorType.NotFound)
                return NotFound();

            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Oda güncellenemedi.");
            return View(model);
        }

        TempData["Success"] = "Oda bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var result = await _roomService.DeleteAsync(id, ct);
        var failure = HandleFailureResult(result, nameof(Index));
        if (failure is not null)
            return failure;

        TempData["Success"] = "Oda silindi.";
        return RedirectToAction(nameof(Index));
    }
}