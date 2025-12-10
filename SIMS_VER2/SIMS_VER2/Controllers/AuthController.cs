using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using SIMS_VER2.Models;
using SIMS_VER2.Models.ViewModels;
using SIMS_VER2.Services;
using System.Security.Claims;

namespace SIMS_VER2.Controllers
{
    public class AuthController : Controller
    {
        private readonly IUserService _userService;

        public AuthController(IUserService userService)
        {
            _userService = userService;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Trim username to handle whitespace
            var trimmedUsername = model.Username?.Trim();
            if (string.IsNullOrWhiteSpace(trimmedUsername))
            {
                ModelState.AddModelError("", "Username is required.");
                return View(model);
            }

            // Check if user exists first (for better error messages)
            var userExists = await _userService.GetByUsernameAsync(trimmedUsername);
            if (userExists == null)
            {
                // User doesn't exist - don't reveal this for security, use generic message
                ModelState.AddModelError("", "Invalid username or password. Please check your credentials and try again.");
                return View(model);
            }

            // Check if account is inactive
            if (!userExists.Active)
                {
                    ModelState.AddModelError("", "Your account is inactive. Please contact administrator.");
                return View(model);
                }

            // Validate password
            var user = await _userService.ValidateUserAsync(trimmedUsername, model.Password);
            if (user == null)
                {
                // Password is incorrect
                    ModelState.AddModelError("", "Invalid username or password. Please check your credentials and try again.");
                return View(model);
            }

            // User is valid and authenticated
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Role, user.Role.ToString())
            };

            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var authProperties = new AuthenticationProperties
            {
                IsPersistent = true
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(claimsIdentity),
                authProperties);

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            // Redirect based on role
            return user.Role switch
            {
                Role.Admin => RedirectToAction("Index", "AdminStudents"),
                Role.Student => RedirectToAction("Dashboard", "StudentDashboard"),
                Role.Faculty => RedirectToAction("Dashboard", "FacultyDashboard"),
                _ => RedirectToAction("Index", "Home")
            };
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Trim username and full name to handle whitespace
            if (!string.IsNullOrWhiteSpace(model.Username))
            {
                model.Username = model.Username.Trim();
            }

            if (!string.IsNullOrWhiteSpace(model.FullName))
            {
                model.FullName = model.FullName.Trim();
            }

            // Validate trimmed values
            if (string.IsNullOrWhiteSpace(model.Username) || model.Username.Length < 3)
            {
                ModelState.AddModelError("", "Username must be at least 3 characters.");
                return View(model);
            }

            if (string.IsNullOrWhiteSpace(model.FullName) || model.FullName.Length < 2)
            {
                ModelState.AddModelError("", "Full name must be at least 2 characters.");
                return View(model);
            }

            try
            {
            var result = await _userService.RegisterStudentAsync(model);
            if (!result)
            {
                    // Check if username already exists
                    var userExists = await _userService.GetByUsernameAsync(model.Username);
                    if (userExists != null)
                    {
                        ModelState.AddModelError("Username", "Username already exists. Please choose a different username.");
                    }
                    else
                    {
                        ModelState.AddModelError("", "Registration failed. Please check your information and try again.");
                    }
                return View(model);
            }

            TempData["Success"] = "Registration successful! Please login.";
            return RedirectToAction(nameof(Login));
            }
            catch (Exception ex)
            {
                // Log exception for debugging
                System.Diagnostics.Debug.WriteLine($"Registration exception: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");
                
                ModelState.AddModelError("", $"An error occurred during registration: {ex.Message}. Please try again.");
                return View(model);
            }
        }

        [HttpPost]
        [HttpGet] // Allow both GET and POST for logout
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}

