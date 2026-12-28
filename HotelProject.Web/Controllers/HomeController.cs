using System.Diagnostics;
using HotelProject.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace HotelProject.Web.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        if (User.Identity?.IsAuthenticated != true)
            return RedirectToAction("Login", "Account");

        return User.IsInRole(HotelProject.Domain.Constants.AppRoles.Admin)
            ? RedirectToAction("Index", "Dashboard")
            : RedirectToAction("Index", "Requests");
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}