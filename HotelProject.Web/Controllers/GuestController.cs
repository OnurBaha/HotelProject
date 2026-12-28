using HotelProject.Application.Interfaces;
using HotelProject.Application.Models;
using HotelProject.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelProject.Web.Controllers;

[AllowAnonymous]
public class GuestController : Controller
{
    private readonly IGuestRequestService _guestRequestService;

    public GuestController(IGuestRequestService guestRequestService)
    {
        _guestRequestService = guestRequestService;
    }

    [HttpGet("/g/{token}")]
    public async Task<IActionResult> Portal(string token, CancellationToken ct)
    {
        var result = await _guestRequestService.GetPortalByTokenAsync(token, ct);
        if (!result.Succeeded)
            return NotFound();

        return View(MapToViewModel(result.Data!, new CreateGuestRequestViewModel()));
    }

    [HttpPost("/g/{token}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Portal(
        string token,
        [Bind(Prefix = "CreateForm")] CreateGuestRequestViewModel createForm,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            var portalResult = await _guestRequestService.GetPortalByTokenAsync(token, ct);
            if (!portalResult.Succeeded)
                return NotFound();

            return View(MapToViewModel(portalResult.Data!, createForm));
        }

        var createResult = await _guestRequestService.CreateRequestAsync(new CreateGuestRequestCommand
        {
            AccessToken = token,
            Category = createForm.Category,
            Priority = createForm.Priority,
            Title = createForm.Title,
            Description = createForm.Description
        }, ct);

        if (!createResult.Succeeded)
        {
            var portalResult = await _guestRequestService.GetPortalByTokenAsync(token, ct);
            if (!portalResult.Succeeded)
                return NotFound();

            ModelState.AddModelError(string.Empty, createResult.ErrorMessage ?? "Talep oluşturulamadı.");
            return View(MapToViewModel(portalResult.Data!, createForm));
        }

        TempData["Success"] = "Talebiniz alındı! Ekibimiz en kısa sürede ilgilenecektir.";
        return RedirectToAction(nameof(Portal), new { token });
    }

    private static GuestPortalViewModel MapToViewModel(
        GuestRoomPortalDto dto,
        CreateGuestRequestViewModel form) => new()
        {
            RoomNumber = dto.RoomNumber,
            Floor = dto.Floor,
            AccessToken = dto.AccessToken,
            CreateForm = form,
            OpenRequests = dto.OpenRequests.Select(r => new GuestOpenRequestItemViewModel
            {
                Id = r.Id,
                Category = r.Category,
                Title = r.Title,
                Description = r.Description,
                Priority = r.Priority,
                Status = r.Status,
                CreatedAt = r.CreatedAt,
                DueDate = r.DueDate
            }).ToList()
        };
}