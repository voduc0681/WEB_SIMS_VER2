using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS_VER2.Models;
using SIMS_VER2.Models.ViewModels;
using SIMS_VER2.Services;

namespace SIMS_VER2.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminStudentsController : Controller
    {
        private readonly IStudentService _studentService;
        private readonly IUserService _userService;

        public AdminStudentsController(IStudentService studentService, IUserService userService)
        {
            _studentService = studentService;
            _userService = userService;
        }

        public async Task<IActionResult> Index(string? searchString)
        {
            var students = await _studentService.GetAllAsync();

            if (!string.IsNullOrEmpty(searchString))
            {
                students = students.Where(s =>
                    s.StudentCode.Contains(searchString, StringComparison.OrdinalIgnoreCase) ||
                    s.FullName.Contains(searchString, StringComparison.OrdinalIgnoreCase) ||
                    (s.Email != null && s.Email.Contains(searchString, StringComparison.OrdinalIgnoreCase))
                ).ToList();
            }

            return View(students);
        }

        [HttpGet]
        public IActionResult Create()
        {
            // Populate dropdown lists for Program and Intake
            ViewBag.Programs = new List<string>
            {
                "Computer Science",
                "Information Technology",
                "Software Engineering",
                "Data Science",
                "Cybersecurity",
                "Business Administration",
                "Accounting",
                "Marketing",
                "Finance",
                "Economics"
            };
            
            ViewBag.Intakes = new List<string>
            {
                "Fall 2024",
                "Spring 2024",
                "Summer 2024",
                "Fall 2023",
                "Spring 2023",
                "Summer 2023",
                "Fall 2025",
                "Spring 2025",
                "Summer 2025"
            };
            
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Student student)
        {
            if (!ModelState.IsValid)
            {
                return View(student);
            }

            try
            {
                await _studentService.CreateAsync(student);
                TempData["Success"] = "Student created successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return View(student);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var student = await _studentService.GetByIdAsync(id);
            if (student == null)
            {
                return NotFound();
            }
            
            // Populate dropdown lists for Program and Intake
            ViewBag.Programs = new List<string>
            {
                "Computer Science",
                "Information Technology",
                "Software Engineering",
                "Data Science",
                "Cybersecurity",
                "Business Administration",
                "Accounting",
                "Marketing",
                "Finance",
                "Economics"
            };
            
            ViewBag.Intakes = new List<string>
            {
                "Fall 2024",
                "Spring 2024",
                "Summer 2024",
                "Fall 2023",
                "Spring 2023",
                "Summer 2023",
                "Fall 2025",
                "Spring 2025",
                "Summer 2025"
            };
            
            return View(student);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Student student)
        {
            if (id != student.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(student);
            }

            try
            {
                await _studentService.UpdateAsync(student);
                TempData["Success"] = "Student updated successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return View(student);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var student = await _studentService.GetByIdAsync(id);
            if (student == null)
            {
                return NotFound();
            }
            return View(student);
        }

        [HttpGet]
        public async Task<IActionResult> EditAccount(int id)
        {
            var student = await _studentService.GetByIdAsync(id);
            if (student == null)
            {
                return NotFound();
            }

            if (student.UserId == null)
            {
                TempData["Error"] = "This student does not have an account yet.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var user = await _userService.GetByIdAsync(student.UserId.Value);
            if (user == null)
            {
                return NotFound();
            }

            var viewModel = new EditUserViewModel
            {
                Id = user.Id,
                Username = user.Username,
                Active = user.Active
            };

            ViewBag.StudentId = student.Id;
            ViewBag.StudentName = student.FullName;
            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditAccount(int id, EditUserViewModel model)
        {
            var student = await _studentService.GetByIdAsync(id);
            if (student == null)
            {
                return NotFound();
            }

            if (student.UserId == null)
            {
                TempData["Error"] = "This student does not have an account yet.";
                return RedirectToAction(nameof(Details), new { id });
            }

            if (student.UserId.Value != model.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                ViewBag.StudentId = student.Id;
                ViewBag.StudentName = student.FullName;
                return View(model);
            }

            try
            {
                var user = await _userService.GetByIdAsync(model.Id);
                if (user == null)
                {
                    return NotFound();
                }

                // Update username and active status
                user.Username = model.Username;
                user.Active = model.Active;

                await _userService.UpdateUserAsync(user);

                // Update password if provided
                if (!string.IsNullOrWhiteSpace(model.NewPassword))
                {
                    await _userService.UpdatePasswordAsync(model.Id, model.NewPassword);
                }

                TempData["Success"] = "Student account updated successfully.";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError("", ex.Message);
                ViewBag.StudentId = student.Id;
                ViewBag.StudentName = student.FullName;
                return View(model);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"An error occurred: {ex.Message}";
                ViewBag.StudentId = student.Id;
                ViewBag.StudentName = student.FullName;
                return View(model);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var result = await _studentService.DeleteAsync(id);
                if (result)
                {
                    TempData["Success"] = "Student deleted successfully.";
                }
                else
                {
                    TempData["Error"] = "Student not found.";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }
    }
}

