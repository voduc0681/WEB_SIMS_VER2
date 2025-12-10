using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SIMS_VER2.Data;
using SIMS_VER2.Services;
using System.Security.Claims;

namespace SIMS_VER2.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminProfileController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IUserService _userService;
        private readonly ILogger<AdminProfileController> _logger;

        public AdminProfileController(
            ApplicationDbContext context,
            IUserService userService,
            ILogger<AdminProfileController> logger)
        {
            _context = context;
            _userService = userService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            try
            {
                var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out var userId))
                {
                    TempData["Error"] = "Invalid user session. Please login again.";
                    return RedirectToAction("Login", "Auth");
                }

                var user = await _userService.GetByIdAsync(userId);
                if (user == null)
                {
                    return NotFound();
                }

                return View(user);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading admin profile");
                TempData["Error"] = "An error occurred while loading your profile.";
                return RedirectToAction("Index", "AdminStudents");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(Models.User user)
        {
            try
            {
                var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out var userId))
                {
                    TempData["Error"] = "Invalid user session. Please login again.";
                    return RedirectToAction("Login", "Auth");
                }

                if (user.Id != userId)
                {
                    return Forbid();
                }

                var existingUser = await _userService.GetByIdAsync(userId);
                if (existingUser == null)
                {
                    return NotFound();
                }

                // Only allow updating username (if not already taken by another user)
                if (!string.IsNullOrEmpty(user.Username) && user.Username != existingUser.Username)
                {
                    var usernameExists = await _userService.UsernameExistsAsync(user.Username);
                    if (usernameExists)
                    {
                        ModelState.AddModelError("Username", "This username is already taken.");
                        return View(existingUser);
                    }
                    existingUser.Username = user.Username;
                }

                _context.Users.Update(existingUser);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Profile updated successfully. Please login again with your new username if changed.";
                return RedirectToAction(nameof(Profile));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating admin profile");
                TempData["Error"] = $"An error occurred: {ex.Message}";
                var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (int.TryParse(userIdClaim, out var userId))
                {
                    var existingUser = await _userService.GetByIdAsync(userId);
                    return View(existingUser);
                }
                return RedirectToAction("Index", "AdminStudents");
            }
        }

        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(SIMS_VER2.Models.ViewModels.ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out var userId))
                {
                    TempData["Error"] = "Invalid user session. Please login again.";
                    return RedirectToAction("Login", "Auth");
                }

                var user = await _userService.GetByIdAsync(userId);
                if (user == null)
                {
                    return NotFound();
                }

                // Verify current password
                var isValidPassword = await _userService.ValidateUserAsync(user.Username, model.CurrentPassword);
                if (isValidPassword == null)
                {
                    ModelState.AddModelError("CurrentPassword", "Current password is incorrect.");
                    return View(model);
                }

                // Update password
                await _userService.UpdatePasswordAsync(userId, model.NewPassword);
                
                // Sign out the user immediately after password change
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                
                TempData["Success"] = "Password changed successfully. Please login again with your new password.";
                return RedirectToAction("Login", "Auth");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error changing password");
                TempData["Error"] = $"An error occurred: {ex.Message}";
                return View(model);
            }
        }
    }
}

