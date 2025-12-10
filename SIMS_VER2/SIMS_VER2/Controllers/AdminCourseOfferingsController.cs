using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SIMS_VER2.Data;
using SIMS_VER2.Models;
using SIMS_VER2.Services;

namespace SIMS_VER2.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminCourseOfferingsController : Controller
    {
        private readonly ICourseOfferingService _offeringService;
        private readonly ICourseService _courseService;
        private readonly ApplicationDbContext _context;

        public AdminCourseOfferingsController(
            ICourseOfferingService offeringService,
            ICourseService courseService,
            ApplicationDbContext context)
        {
            _offeringService = offeringService;
            _courseService = courseService;
            _context = context;
        }

        public async Task<IActionResult> Index(string? semester, int? year, int? courseId)
        {
            var offerings = await _offeringService.GetAllAsync();

            if (!string.IsNullOrEmpty(semester))
            {
                offerings = offerings.Where(o => o.Semester == semester).ToList();
            }

            if (year.HasValue)
            {
                offerings = offerings.Where(o => o.Year == year.Value).ToList();
            }

            if (courseId.HasValue)
            {
                offerings = offerings.Where(o => o.CourseId == courseId.Value).ToList();
            }

            ViewBag.Courses = new SelectList(await _courseService.GetAllAsync(), "Id", "CourseName");
            return View(offerings);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var courses = await _courseService.GetAllAsync();
            var instructors = await _context.Users
                .Where(u => u.Role == Role.Faculty && u.Active)
                .OrderBy(u => u.Username)
                .ToListAsync();

            ViewBag.Courses = new SelectList(courses, "Id", "CourseName");
            ViewBag.Instructors = new SelectList(instructors, "Id", "Username");
            
            if (!instructors.Any())
            {
                TempData["Warning"] = "No active faculty members found. Please create faculty accounts first.";
            }
            
            // Return empty model - let user fill in values
            return View(new CourseOffering());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CourseOffering offering)
        {
            // Reload dropdowns
            var courses = await _courseService.GetAllAsync();
            var instructors = await _context.Users
                .Where(u => u.Role == Role.Faculty && u.Active)
                .OrderBy(u => u.Username)
                .ToListAsync();

            ViewBag.Courses = new SelectList(courses, "Id", "CourseName", offering.CourseId);
            ViewBag.Instructors = new SelectList(instructors, "Id", "Username", offering.InstructorUserId);

            // Clear ModelState errors for fields we want to validate manually
            // This prevents default validation messages from showing
            ModelState.Remove("CourseId");
            ModelState.Remove("Course"); // Navigation property
            ModelState.Remove("Semester");
            ModelState.Remove("ClassCode");
            ModelState.Remove("Year");
            ModelState.Remove("MaxStudents");
            ModelState.Remove("Status");

            // Custom validation with user-friendly messages
            bool hasErrors = false;

            // Validate CourseId
            if (offering.CourseId <= 0)
            {
                ModelState.AddModelError("CourseId", "Please select a course.");
                hasErrors = true;
            }
            else
            {
                // Validate CourseId exists
                var courseExists = await _courseService.GetByIdAsync(offering.CourseId);
                if (courseExists == null)
                {
                    ModelState.AddModelError("CourseId", "Selected course does not exist.");
                    hasErrors = true;
                }
            }

            // Validate Semester
            if (string.IsNullOrWhiteSpace(offering.Semester))
            {
                ModelState.AddModelError("Semester", "Semester is required.");
                hasErrors = true;
            }
            else if (offering.Semester.Trim().Length > 20)
            {
                ModelState.AddModelError("Semester", "Semester must not exceed 20 characters.");
                hasErrors = true;
            }
            else
            {
                offering.Semester = offering.Semester.Trim();
            }

            // Validate ClassCode
            if (string.IsNullOrWhiteSpace(offering.ClassCode))
            {
                ModelState.AddModelError("ClassCode", "Class Code is required.");
                hasErrors = true;
            }
            else if (offering.ClassCode.Trim().Length > 20)
            {
                ModelState.AddModelError("ClassCode", "Class Code must not exceed 20 characters.");
                hasErrors = true;
            }
            else
            {
                offering.ClassCode = offering.ClassCode.Trim();
            }

            // Validate Year
            if (offering.Year < 2020 || offering.Year > 2100)
            {
                ModelState.AddModelError("Year", "Year must be between 2020 and 2100.");
                hasErrors = true;
            }

            // Validate MaxStudents
            if (offering.MaxStudents < 1)
            {
                ModelState.AddModelError("MaxStudents", "Max Students must be at least 1.");
                hasErrors = true;
            }
            else if (offering.MaxStudents > 1000)
            {
                ModelState.AddModelError("MaxStudents", "Max Students must not exceed 1000.");
                hasErrors = true;
            }

            // Set default Status if empty
            if (string.IsNullOrWhiteSpace(offering.Status))
            {
                offering.Status = "OPEN";
            }
            else
            {
                offering.Status = offering.Status.Trim();
            }

            // Validate that InstructorUserId is valid if provided
            if (offering.InstructorUserId.HasValue)
            {
                var instructorExists = await _context.Users
                    .AnyAsync(u => u.Id == offering.InstructorUserId.Value && 
                                   u.Role == Role.Faculty && 
                                   u.Active);
                if (!instructorExists)
                {
                    ModelState.AddModelError("InstructorUserId", "Selected instructor is not valid or inactive.");
                }
            }

            // Check for duplicate offering (same CourseId, Semester, Year, ClassCode)
            if (offering.CourseId > 0 && !string.IsNullOrWhiteSpace(offering.Semester) && 
                !string.IsNullOrWhiteSpace(offering.ClassCode) && offering.Year > 0)
            {
                var duplicateExists = await _context.CourseOfferings
                    .AnyAsync(co => co.CourseId == offering.CourseId &&
                                   co.Semester == offering.Semester &&
                                   co.Year == offering.Year &&
                                   co.ClassCode == offering.ClassCode);
                if (duplicateExists)
                {
                    ModelState.AddModelError("", "A course offering with the same Course, Semester, Year, and Class Code already exists.");
                }
            }

            // If we have validation errors, return to view
            if (hasErrors || !ModelState.IsValid)
            {
                return View(offering);
            }

            try
            {
                // Ensure Status has a default value
                if (string.IsNullOrWhiteSpace(offering.Status))
                {
                    offering.Status = "OPEN";
                }

                await _offeringService.CreateAsync(offering);
                TempData["Success"] = $"Course offering '{offering.ClassCode}' created successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException ex)
            {
                var errorMessage = ex.InnerException?.Message ?? ex.Message;
                
                // Log the full exception for debugging
                System.Diagnostics.Debug.WriteLine($"DbUpdateException: {errorMessage}");
                System.Diagnostics.Debug.WriteLine($"Stack Trace: {ex.StackTrace}");
                
                // Check for specific database errors
                if (errorMessage.Contains("UNIQUE") || errorMessage.Contains("duplicate") || 
                    errorMessage.Contains("IX_CourseOfferings") || errorMessage.Contains("cannot insert duplicate"))
                {
                    ModelState.AddModelError("", "A course offering with the same Course, Semester, Year, and Class Code already exists. Please use different values.");
                }
                else if (errorMessage.Contains("FOREIGN KEY") || errorMessage.Contains("FK_"))
                {
                    if (errorMessage.Contains("CourseId") || errorMessage.Contains("Courses"))
                    {
                        ModelState.AddModelError("CourseId", "Selected course is invalid or does not exist.");
                    }
                    else if (errorMessage.Contains("InstructorUserId") || errorMessage.Contains("Users"))
                    {
                        ModelState.AddModelError("InstructorUserId", "Selected instructor is invalid or does not exist.");
                    }
                    else
                    {
                        ModelState.AddModelError("", $"Database constraint error. Please check all fields are valid.");
                    }
                }
                else if (errorMessage.Contains("NOT NULL") || errorMessage.Contains("required"))
                {
                    ModelState.AddModelError("", "Please fill in all required fields.");
                }
                else
                {
                    ModelState.AddModelError("", $"Database error: {errorMessage}");
                }
                
                TempData["Error"] = $"Failed to create course offering. Please check the errors below.";
                return View(offering);
            }
            catch (Exception ex)
            {
                // Log the full exception for debugging
                System.Diagnostics.Debug.WriteLine($"Exception: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack Trace: {ex.StackTrace}");
                
                ModelState.AddModelError("", $"An error occurred: {ex.Message}");
                TempData["Error"] = $"An error occurred: {ex.Message}";
                return View(offering);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var offering = await _offeringService.GetByIdAsync(id);
            if (offering == null)
            {
                return NotFound();
            }

            ViewBag.Courses = new SelectList(await _courseService.GetAllAsync(), "Id", "CourseName", offering.CourseId);
            ViewBag.Instructors = new SelectList(
                await _context.Users.Where(u => u.Role == Role.Faculty && u.Active).ToListAsync(),
                "Id", "Username", offering.InstructorUserId);
            return View(offering);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, CourseOffering offering)
        {
            if (id != offering.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Courses = new SelectList(await _courseService.GetAllAsync(), "Id", "CourseName", offering.CourseId);
                ViewBag.Instructors = new SelectList(
                    await _context.Users.Where(u => u.Role == Role.Faculty && u.Active).ToListAsync(),
                    "Id", "Username", offering.InstructorUserId);
                return View(offering);
            }

            try
            {
                await _offeringService.UpdateAsync(offering);
                TempData["Success"] = "Course offering updated successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                ViewBag.Courses = new SelectList(await _courseService.GetAllAsync(), "Id", "CourseName", offering.CourseId);
                ViewBag.Instructors = new SelectList(
                    await _context.Users.Where(u => u.Role == Role.Faculty && u.Active).ToListAsync(),
                    "Id", "Username", offering.InstructorUserId);
                return View(offering);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var offering = await _offeringService.GetByIdAsync(id);
            if (offering == null)
            {
                return NotFound();
            }
            return View(offering);
        }

        [HttpGet]
        public async Task<IActionResult> Students(int id)
        {
            var offering = await _offeringService.GetByIdAsync(id);
            if (offering == null)
            {
                return NotFound();
            }

            var enrollments = await _context.Enrollments
                .Include(e => e.Student)
                .Where(e => e.CourseOfferingId == id)
                .ToListAsync();

            ViewBag.Offering = offering;
            ViewBag.Students = new SelectList(await _context.Students.ToListAsync(), "Id", "FullName");
            return View(enrollments);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddStudent(int offeringId, int studentId)
        {
            try
            {
                var enrollment = new Enrollment
                {
                    StudentId = studentId,
                    CourseOfferingId = offeringId,
                    Status = "ENROLLED"
                };

                await _context.Enrollments.AddAsync(enrollment);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Student added to class successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Students), new { id = offeringId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveStudent(int offeringId, int enrollmentId)
        {
            try
            {
                var enrollment = await _context.Enrollments.FindAsync(enrollmentId);
                if (enrollment != null)
                {
                    _context.Enrollments.Remove(enrollment);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Student removed from class successfully.";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Students), new { id = offeringId });
        }
    }
}

