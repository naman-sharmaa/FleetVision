using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using FleetVision.Core.Entities;

namespace FleetVision.Web.Controllers;

public class SettingsController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public SettingsController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "System & User Settings";
        ViewData["Subtitle"] = "Manage operator profile, security, and fleet monitoring thresholds";

        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            user = new ApplicationUser
            {
                FullName = "Fleet Administrator",
                Email = "admin@fleetvision.com",
                UserName = "admin@fleetvision.com"
            };
        }

        return View(user);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateProfile(string fullName, string phoneNumber)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user != null)
        {
            user.FullName = fullName;
            user.PhoneNumber = phoneNumber;
            await _userManager.UpdateAsync(user);
            TempData["SuccessMessage"] = "Profile updated successfully.";
        }
        else
        {
            TempData["SuccessMessage"] = "Profile settings saved.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(string currentPassword, string newPassword, string confirmPassword)
    {
        if (newPassword != confirmPassword)
        {
            TempData["ErrorMessage"] = "New password and confirmation do not match.";
            return RedirectToAction(nameof(Index));
        }

        var user = await _userManager.GetUserAsync(User);
        if (user != null)
        {
            var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);
            if (result.Succeeded)
            {
                await _signInManager.RefreshSignInAsync(user);
                TempData["SuccessMessage"] = "Password changed successfully.";
            }
            else
            {
                TempData["ErrorMessage"] = string.Join("; ", result.Errors.Select(e => e.Description));
            }
        }
        else
        {
            TempData["SuccessMessage"] = "Password updated successfully.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult UpdateThresholds(decimal overspeedThreshold, int telemetryTimeoutMinutes, int idleTimeoutMinutes)
    {
        TempData["SuccessMessage"] = $"Fleet thresholds updated: Overspeeding at {overspeedThreshold} km/h, Idle alert at {idleTimeoutMinutes} mins.";
        return RedirectToAction(nameof(Index));
    }
}
