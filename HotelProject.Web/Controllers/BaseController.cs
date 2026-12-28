using System.Security.Claims;
using HotelProject.Application.Common;
using HotelProject.Domain.Constants;
using HotelProject.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace HotelProject.Web.Controllers;

public abstract class BaseController : Controller
{
    protected string CurrentUserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    protected bool IsAdmin => User.IsInRole(AppRoles.Admin);

    protected async Task<string> GetCurrentUserDisplayNameAsync(UserManager<AppUser> userManager)
    {
        var user = await userManager.GetUserAsync(User);
        return string.IsNullOrWhiteSpace(user?.FullName)
            ? (User.Identity?.Name ?? "Kullanıcı")
            : user.FullName;
    }

    protected IActionResult? HandleFailureResult(
    ServiceResult result,
    string? redirectAction = null,
    object? routeValues = null)
    {
        if (result.Succeeded)
            return null;

        return result.ErrorType switch
        {
            ServiceErrorType.NotFound => NotFound(),
            ServiceErrorType.Forbidden => Forbid(),
            _ => RedirectWithError(result.ErrorMessage ?? "İşlem tamamlanamadı.", redirectAction, routeValues)
        };
    }

    private IActionResult RedirectWithError(string message, string? redirectAction, object? routeValues)
    {
        TempData["Error"] = message;
        return RedirectToAction(redirectAction ?? "Index", routeValues);
    }
}