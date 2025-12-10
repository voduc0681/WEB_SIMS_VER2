using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SIMS_VER2.Data;
using SIMS_VER2.Models;
using SIMS_VER2.Models.ViewModels;
using SIMS_VER2.Services;

namespace SIMS_VER2.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminFacultyController : Controller
    {
        private readonly IUserService _userService;
        private readonly ApplicationDbContext _context;

        public AdminFacultyController(IUserService userService, ApplicationDbContext context)
        {
            _userService = userService;
            _context = context;
        }

        public async Task<IActionResult> Index(string? searchString)
        {
            var faculty = await _userService.GetAllFacultyAsync();

            if (!string.IsNullOrEmpty(searchString))
            {
                faculty = faculty.Where(f =>
                    f.Username.Contains(searchString, StringComparison.OrdinalIgnoreCase)
                ).ToList();
            }

            return View(faculty);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateFacultyViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Trim username
            if (!string.IsNullOrWhiteSpace(model.Username))
            {
                model.Username = model.Username.Trim();
            }

            // Validate username length after trim
            if (model.Username.Length < 3)
            {
                ModelState.AddModelError("Username", "Username must be at least 3 characters.");
                return View(model);
            }

            try
            {
                var user = await _userService.CreateFacultyAsync(model.Username, model.Password);
                TempData["Success"] = $"Faculty account '{user.Username}' created successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View(model);
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"An error occurred: {ex.Message}");
                TempData["Error"] = $"An error occurred: {ex.Message}";
                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var user = await _userService.GetByIdAsync(id);
            if (user == null || user.Role != Role.Faculty)
            {
                return NotFound();
            }

            var viewModel = new EditUserViewModel
            {
                Id = user.Id,
                Username = user.Username,
                Active = user.Active
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, EditUserViewModel model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }

            // Clear ModelState for custom validation
            ModelState.Remove("Username");
            ModelState.Remove("NewPassword");
            ModelState.Remove("ConfirmPassword");
            ModelState.Remove("Active");

            // Custom validation
            bool hasErrors = false;

            // Validate username
            if (string.IsNullOrWhiteSpace(model.Username))
            {
                ModelState.AddModelError("Username", "Username is required.");
                hasErrors = true;
            }
            else
            {
                var trimmedUsername = model.Username.Trim();
                if (trimmedUsername.Length < 3)
                {
                    ModelState.AddModelError("Username", "Username must be at least 3 characters.");
                    hasErrors = true;
                }
                else if (trimmedUsername.Length > 50)
                {
                    ModelState.AddModelError("Username", "Username must not exceed 50 characters.");
                    hasErrors = true;
                }
            }

            // Custom validation for password
            if (!string.IsNullOrWhiteSpace(model.NewPassword))
            {
                if (model.NewPassword.Length < 6)
                {
                    ModelState.AddModelError("NewPassword", "Password must be at least 6 characters.");
                    hasErrors = true;
                }
                else if (model.NewPassword.Length > 100)
                {
                    ModelState.AddModelError("NewPassword", "Password must not exceed 100 characters.");
                    hasErrors = true;
                }
                
                if (model.NewPassword != model.ConfirmPassword)
                {
                    ModelState.AddModelError("ConfirmPassword", "Password confirmation does not match.");
                    hasErrors = true;
                }
            }
            else if (!string.IsNullOrWhiteSpace(model.ConfirmPassword))
            {
                // If confirm password is filled but new password is empty
                ModelState.AddModelError("NewPassword", "Please enter a new password.");
                hasErrors = true;
            }

            if (hasErrors)
            {
                return View(model);
            }

            try
            {
                var user = await _userService.GetByIdAsync(id);
                if (user == null || user.Role != Role.Faculty)
                {
                    return NotFound();
                }

                // Check if username is being changed and if new username already exists
                var trimmedUsername = model.Username.Trim();
                if (trimmedUsername != user.Username)
                {
                    var usernameExists = await _userService.UsernameExistsAsync(trimmedUsername);
                    if (usernameExists)
                    {
                        ModelState.AddModelError("Username", "This username is already taken. Please choose a different username.");
                        return View(model);
                    }
                }

                // Update username and active status
                user.Username = trimmedUsername;
                user.Active = model.Active;

                await _userService.UpdateUserAsync(user);

                // Update password if provided
                if (!string.IsNullOrWhiteSpace(model.NewPassword))
                {
                    await _userService.UpdatePasswordAsync(id, model.NewPassword);
                    TempData["Success"] = $"Faculty account '{user.Username}' and password updated successfully.";
                }
                else
                {
                    TempData["Success"] = $"Faculty account '{user.Username}' updated successfully.";
                }

                return RedirectToAction(nameof(Index));
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View(model);
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"An error occurred: {ex.Message}");
                TempData["Error"] = $"An error occurred: {ex.Message}";
                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var user = await _userService.GetByIdAsync(id);
            if (user == null || user.Role != Role.Faculty)
            {
                return NotFound();
            }

            // Get course offerings assigned to this faculty
            var courseOfferings = await _context.CourseOfferings
                .Include(co => co.Course)
                .Where(co => co.InstructorUserId == id)
                .OrderBy(co => co.Year)
                .ThenBy(co => co.Semester)
                .ToListAsync();

            ViewBag.CourseOfferings = courseOfferings;
            ViewBag.OfferingCount = courseOfferings.Count;

            return View(user);
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var user = await _userService.GetByIdAsync(id);
            if (user == null || user.Role != Role.Faculty)
            {
                return NotFound();
            }

            // Check if user has course offerings
            var courseOfferings = await _context.CourseOfferings
                .Include(co => co.Course)
                .Where(co => co.InstructorUserId == id)
                .ToListAsync();

            ViewBag.CourseOfferings = courseOfferings;
            ViewBag.HasOfferings = courseOfferings.Any();

            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                var user = await _userService.GetByIdAsync(id);
                if (user == null || user.Role != Role.Faculty)
                {
                    return NotFound();
                }

                // Check if user has course offerings
                var hasOfferings = await _context.CourseOfferings
                    .AnyAsync(co => co.InstructorUserId == id);

                if (hasOfferings)
                {
                    // Deactivate instead of delete
                    user.Active = false;
                    await _userService.UpdateUserAsync(user);
                    TempData["Success"] = $"Faculty account '{user.Username}' has been deactivated (cannot delete because they are assigned to course offerings).";
                }
                else
                {
                    // Can delete
                    var result = await _userService.DeleteUserAsync(id);
                    if (result)
                    {
                        TempData["Success"] = $"Faculty account '{user.Username}' deleted successfully.";
                    }
                    else
                    {
                        TempData["Error"] = "Failed to delete faculty account.";
                    }
                }

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"An error occurred: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
        }
    }
}
