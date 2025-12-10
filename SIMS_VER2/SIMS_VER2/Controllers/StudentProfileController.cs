using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS_VER2.Models;
using SIMS_VER2.Models.ViewModels;
using SIMS_VER2.Services;
using System.Security.Claims;

namespace SIMS_VER2.Controllers
{
    [Authorize(Roles = "Student")]
    public class StudentProfileController : Controller
    {
        private readonly IStudentService _studentService;
        private readonly IUserService _userService;

        public StudentProfileController(IStudentService studentService, IUserService userService)
        {
            _studentService = studentService;
            _userService = userService;
        }

        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var student = await _studentService.GetByUserIdAsync(userId);

            if (student == null)
            {
                return NotFound();
            }

            return View(student);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(Student student)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var existingStudent = await _studentService.GetByUserIdAsync(userId);

            if (existingStudent == null)
            {
                TempData["Error"] = "Student information not found.";
                return RedirectToAction("Dashboard", "StudentDashboard");
            }

            // Clear ModelState for fields we want to validate manually
            ModelState.Remove("Id");
            ModelState.Remove("StudentCode");
            ModelState.Remove("Program");
            ModelState.Remove("Intake");
            ModelState.Remove("Status");
            ModelState.Remove("UserId");
            ModelState.Remove("User");

            // Trim and validate input
            if (!string.IsNullOrWhiteSpace(student.FullName))
            {
                existingStudent.FullName = student.FullName.Trim();
            }
            else
            {
                ModelState.AddModelError("FullName", "Full Name is required.");
            }

            if (!string.IsNullOrWhiteSpace(student.Email))
            {
                existingStudent.Email = student.Email.Trim();
            }
            else
            {
                existingStudent.Email = null;
            }

            if (!string.IsNullOrWhiteSpace(student.Phone))
            {
                existingStudent.Phone = student.Phone.Trim();
            }
            else
            {
                existingStudent.Phone = null;
            }

            if (!string.IsNullOrWhiteSpace(student.Address))
            {
                existingStudent.Address = student.Address.Trim();
            }
            else
            {
                existingStudent.Address = null;
            }

            existingStudent.Gender = !string.IsNullOrWhiteSpace(student.Gender) ? student.Gender.Trim() : null;
            existingStudent.DateOfBirth = student.DateOfBirth;

            // Validate email format if provided
            if (!string.IsNullOrEmpty(existingStudent.Email) && !existingStudent.Email.Contains("@"))
            {
                ModelState.AddModelError("Email", "Email format is invalid.");
            }

            if (!ModelState.IsValid)
            {
                return View(existingStudent);
            }

            try
            {
                await _studentService.UpdateAsync(existingStudent);
                TempData["Success"] = "Information updated successfully!";
                
                // Redirect to Dashboard to see updated Personal Information
                return RedirectToAction("Dashboard", "StudentDashboard");
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error updating information: {ex.Message}";
                
                // Reload student data on error
                var reloadedStudent = await _studentService.GetByUserIdAsync(userId);
                if (reloadedStudent != null)
                {
                    return View(reloadedStudent);
                }
                
                return View(existingStudent);
            }
        }

        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View(new ChangePasswordViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (model == null)
            {
                TempData["Error"] = "Invalid data.";
                return RedirectToAction(nameof(ChangePassword));
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out var userId))
                {
                    TempData["Error"] = "Invalid session. Please login again.";
                    return RedirectToAction("Login", "Auth");
                }

                var user = await _userService.GetByIdAsync(userId);
                
                if (user == null)
                {
                    TempData["Error"] = "User account not found.";
                    return RedirectToAction("Login", "Auth");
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
                
                TempData["Success"] = "Password changed successfully! Please login again with your new password.";
                return RedirectToAction("Login", "Auth");
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error changing password: {ex.Message}";
                return View(model);
            }
        }
    }
}

