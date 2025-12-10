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
    public class AdminClassesController : Controller
    {
        private readonly IClassService _classService;
        private readonly IClassCourseService _classCourseService;
        private readonly IClassEnrollmentService _classEnrollmentService;
        private readonly ICourseService _courseService;
        private readonly IStudentService _studentService;
        private readonly ApplicationDbContext _context;

        public AdminClassesController(
            IClassService classService,
            IClassCourseService classCourseService,
            IClassEnrollmentService classEnrollmentService,
            ICourseService courseService,
            IStudentService studentService,
            ApplicationDbContext context)
        {
            _classService = classService;
            _classCourseService = classCourseService;
            _classEnrollmentService = classEnrollmentService;
            _courseService = courseService;
            _studentService = studentService;
            _context = context;
        }

        public async Task<IActionResult> Index(string? searchString, string? semester, int? year)
        {
            var classes = await _classService.GetAllAsync();

            if (!string.IsNullOrEmpty(searchString))
            {
                classes = classes.Where(c =>
                    c.ClassCode.Contains(searchString, StringComparison.OrdinalIgnoreCase) ||
                    c.ClassName.Contains(searchString, StringComparison.OrdinalIgnoreCase) ||
                    (c.Program != null && c.Program.Contains(searchString, StringComparison.OrdinalIgnoreCase))
                ).ToList();
            }

            if (!string.IsNullOrEmpty(semester))
            {
                classes = classes.Where(c => c.Semester == semester).ToList();
            }

            if (year.HasValue)
            {
                classes = classes.Where(c => c.Year == year.Value).ToList();
            }

            return View(classes);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var instructors = await _context.Users
                .Where(u => u.Role == Role.Faculty && u.Active)
                .OrderBy(u => u.Username)
                .ToListAsync();

            ViewBag.Instructors = new SelectList(instructors, "Id", "Username");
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

            // Set default values
            var currentYear = DateTime.Now.Year;
            var currentMonth = DateTime.Now.Month;
            var defaultSemester = currentMonth >= 1 && currentMonth <= 5 ? "Spring" : 
                                 currentMonth >= 6 && currentMonth <= 8 ? "Summer" : "Fall";
            
            ViewBag.DefaultYear = currentYear;
            ViewBag.DefaultSemester = defaultSemester;
            ViewBag.DefaultMaxStudents = 30;

            // Generate years list (from 2020 to current year + 5)
            var years = new List<int>();
            for (int year = 2020; year <= currentYear + 5; year++)
            {
                years.Add(year);
            }
            ViewBag.Years = years;

            // Common MaxStudents values
            ViewBag.MaxStudentsOptions = new List<int> { 20, 25, 30, 35, 40, 50, 60, 80, 100 };

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Class classEntity)
        {
            // Reload dropdowns
            var instructors = await _context.Users
                .Where(u => u.Role == Role.Faculty && u.Active)
                .OrderBy(u => u.Username)
                .ToListAsync();

            ViewBag.Instructors = new SelectList(instructors, "Id", "Username", classEntity.InstructorUserId);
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

            if (!ModelState.IsValid)
            {
                return View(classEntity);
            }

            // Validate instructor if provided
            if (classEntity.InstructorUserId.HasValue)
            {
                var instructor = await _context.Users
                    .FirstOrDefaultAsync(u => u.Id == classEntity.InstructorUserId.Value && 
                                             u.Role == Role.Faculty && u.Active);
                if (instructor == null)
                {
                    ModelState.AddModelError("InstructorUserId", "Invalid instructor selected.");
                    return View(classEntity);
                }
            }

            // Set default status
            if (string.IsNullOrWhiteSpace(classEntity.Status))
            {
                classEntity.Status = "OPEN";
            }

            try
            {
                // Ensure Year and MaxStudents are set correctly from dropdowns
                if (classEntity.Year == 0)
                {
                    ModelState.AddModelError("Year", "Year is required.");
                    return View(classEntity);
                }
                
                if (classEntity.MaxStudents == 0)
                {
                    ModelState.AddModelError("MaxStudents", "MaxStudents is required.");
                    return View(classEntity);
                }

                await _classService.CreateAsync(classEntity);
                TempData["Success"] = $"Class '{classEntity.ClassCode}' created successfully. You can now assign courses and students.";
                // Redirect to Details page for quick setup
                return RedirectToAction(nameof(Details), new { id = classEntity.Id });
            }
            catch (DbUpdateException dbEx)
            {
                // Handle database-specific errors
                string errorMessage = "An error occurred while saving the class.";
                
                if (dbEx.InnerException != null)
                {
                    var innerEx = dbEx.InnerException;
                    if (innerEx.Message.Contains("IX_Classes_ClassCode_Semester_Year") || 
                        innerEx.Message.Contains("duplicate key") ||
                        innerEx.Message.Contains("UNIQUE KEY"))
                    {
                        errorMessage = $"A class with ClassCode '{classEntity.ClassCode}', Semester '{classEntity.Semester}', and Year '{classEntity.Year}' already exists. Please use a different ClassCode or change the Semester/Year combination.";
                    }
                    else
                    {
                        errorMessage = innerEx.Message;
                    }
                }
                
                TempData["Error"] = errorMessage;
                
                // Reload dropdowns on error (reuse existing instructors variable)
                instructors = await _context.Users
                    .Where(u => u.Role == Role.Faculty && u.Active)
                    .OrderBy(u => u.Username)
                    .ToListAsync();

                ViewBag.Instructors = new SelectList(instructors, "Id", "Username", classEntity.InstructorUserId);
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
                
                // Add Years and MaxStudentsOptions for the view
                var currentYear = DateTime.Now.Year;
                var years = new List<int>();
                for (int year = 2020; year <= currentYear + 5; year++)
                {
                    years.Add(year);
                }
                ViewBag.Years = years;
                ViewBag.MaxStudentsOptions = new List<int> { 20, 25, 30, 35, 40, 50, 60, 80, 100 };
                ViewBag.DefaultYear = currentYear;
                ViewBag.DefaultSemester = ViewBag.DefaultSemester ?? "Fall";
                ViewBag.DefaultMaxStudents = 30;
                
                return View(classEntity);
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                
                // Reload dropdowns on error (reuse existing instructors variable)
                instructors = await _context.Users
                    .Where(u => u.Role == Role.Faculty && u.Active)
                    .OrderBy(u => u.Username)
                    .ToListAsync();

                ViewBag.Instructors = new SelectList(instructors, "Id", "Username", classEntity.InstructorUserId);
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
                
                // Add Years and MaxStudentsOptions for the view
                var currentYear = DateTime.Now.Year;
                var years = new List<int>();
                for (int year = 2020; year <= currentYear + 5; year++)
                {
                    years.Add(year);
                }
                ViewBag.Years = years;
                ViewBag.MaxStudentsOptions = new List<int> { 20, 25, 30, 35, 40, 50, 60, 80, 100 };
                ViewBag.DefaultYear = currentYear;
                ViewBag.DefaultSemester = ViewBag.DefaultSemester ?? "Fall";
                ViewBag.DefaultMaxStudents = 30;
                
                return View(classEntity);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var classEntity = await _classService.GetByIdAsync(id);
            if (classEntity == null)
            {
                return NotFound();
            }

            var instructors = await _context.Users
                .Where(u => u.Role == Role.Faculty && u.Active)
                .OrderBy(u => u.Username)
                .ToListAsync();

            ViewBag.Instructors = new SelectList(instructors, "Id", "Username", classEntity.InstructorUserId);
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

            return View(classEntity);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Class classEntity)
        {
            if (id != classEntity.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                var instructors = await _context.Users
                    .Where(u => u.Role == Role.Faculty && u.Active)
                    .OrderBy(u => u.Username)
                    .ToListAsync();

                ViewBag.Instructors = new SelectList(instructors, "Id", "Username", classEntity.InstructorUserId);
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
                return View(classEntity);
            }

            try
            {
                await _classService.UpdateAsync(classEntity);
                TempData["Success"] = "Class updated successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                var instructors = await _context.Users
                    .Where(u => u.Role == Role.Faculty && u.Active)
                    .OrderBy(u => u.Username)
                    .ToListAsync();

                ViewBag.Instructors = new SelectList(instructors, "Id", "Username", classEntity.InstructorUserId);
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
                return View(classEntity);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var classEntity = await _classService.GetByIdWithDetailsAsync(id);
            if (classEntity == null)
            {
                return NotFound();
            }

            ViewBag.CanAssignFaculty = await _classService.CanAssignFacultyAsync(id);
            ViewBag.StudentCount = classEntity.ClassEnrollments.Count;
            ViewBag.CourseCount = classEntity.ClassCourses.Count;

            return View(classEntity);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var result = await _classService.DeleteAsync(id);
                if (result)
                {
                    TempData["Success"] = "Class deleted successfully.";
                }
                else
                {
                    TempData["Error"] = "Class not found.";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        // Assign Course To Class
        [HttpGet]
        public async Task<IActionResult> AssignCourse(int id)
        {
            var classEntity = await _classService.GetByIdAsync(id);
            if (classEntity == null)
            {
                return NotFound();
            }

            // Logical: Only show courses with the same Program as the class (if class has Program)
            // If class doesn't have Program, show all courses
            IEnumerable<Course> availableCourses;
            if (!string.IsNullOrEmpty(classEntity.Program))
            {
                availableCourses = await _courseService.GetByProgramAsync(classEntity.Program);
            }
            else
            {
                availableCourses = await _courseService.GetAllAsync();
            }

            // Remove already assigned courses
            var assignedCourses = await _classCourseService.GetByClassIdAsync(id);
            var assignedCourseIds = assignedCourses.Select(cc => cc.CourseId).ToList();
            availableCourses = availableCourses.Where(c => !assignedCourseIds.Contains(c.Id)).ToList();

            var instructors = await _context.Users
                .Where(u => u.Role == Role.Faculty && u.Active)
                .OrderBy(u => u.Username)
                .ToListAsync();

            ViewBag.Class = classEntity;
            ViewBag.AvailableCourses = new SelectList(availableCourses, "Id", "CourseName");
            ViewBag.Instructors = new SelectList(instructors, "Id", "Username");
            ViewBag.ProgramFilter = classEntity.Program;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignCourse(int id, int courseId, int? instructorUserId)
        {
            try
            {
                // Validation: Check Program matching (logical)
                var classEntity = await _classService.GetByIdAsync(id);
                if (classEntity == null)
                {
                    TempData["Error"] = "Class not found.";
                    return RedirectToAction(nameof(Index));
                }

                var course = await _courseService.GetByIdAsync(courseId);
                if (course == null)
                {
                    TempData["Error"] = "Course not found.";
                    return RedirectToAction(nameof(Details), new { id });
                }

                // Check Program matching (if class has Program)
                if (!string.IsNullOrEmpty(classEntity.Program) && 
                    !string.IsNullOrEmpty(course.Program) && 
                    classEntity.Program != course.Program)
                {
                    TempData["Error"] = $"Cannot assign course '{course.CourseCode}' to class '{classEntity.ClassCode}'. Program mismatch: Course is '{course.Program}' but Class is '{classEntity.Program}'.";
                    return RedirectToAction(nameof(AssignCourse), new { id });
                }

                await _classCourseService.AssignCourseToClassAsync(id, courseId, instructorUserId);
                TempData["Success"] = $"Course '{course.CourseCode}' assigned to class '{classEntity.ClassCode}' successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveCourse(int id, int courseId)
        {
            try
            {
                await _classCourseService.RemoveCourseFromClassAsync(id, courseId);
                TempData["Success"] = "Course removed from class successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        // Assign Student To Class
        [HttpGet]
        public async Task<IActionResult> Students(int id)
        {
            var classEntity = await _classService.GetByIdAsync(id);
            if (classEntity == null)
            {
                return NotFound();
            }

            var enrollments = await _classEnrollmentService.GetByClassIdAsync(id);
            var allStudents = await _studentService.GetAllAsync();
            var enrolledStudentIds = enrollments.Select(e => e.StudentId).ToList();
            var availableStudents = allStudents.Where(s => !enrolledStudentIds.Contains(s.Id)).ToList();

            ViewBag.Class = classEntity;
            ViewBag.AvailableStudents = new SelectList(availableStudents, "Id", "FullName");

            return View(enrollments);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddStudent(int id, int studentId)
        {
            try
            {
                await _classEnrollmentService.EnrollStudentAsync(id, studentId);
                TempData["Success"] = "Student added to class successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Students), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveStudent(int id, int studentId)
        {
            try
            {
                await _classEnrollmentService.RemoveStudentAsync(id, studentId);
                TempData["Success"] = "Student removed from class successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Students), new { id });
        }

        // Assign Faculty to Class (only after class has courses and students)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignFaculty(int id, int? instructorUserId)
        {
            try
            {
                // Check if class can have faculty assigned
                var canAssign = await _classService.CanAssignFacultyAsync(id);
                if (!canAssign)
                {
                    TempData["Error"] = "Cannot assign faculty. Class must have at least one course and one student.";
                    return RedirectToAction(nameof(Details), new { id });
                }

                var classEntity = await _classService.GetByIdAsync(id);
                if (classEntity == null)
                {
                    return NotFound();
                }

                // Validate instructor if provided
                if (instructorUserId.HasValue)
                {
                    var instructor = await _context.Users
                        .FirstOrDefaultAsync(u => u.Id == instructorUserId.Value && 
                                                 u.Role == Role.Faculty && u.Active);
                    if (instructor == null)
                    {
                        TempData["Error"] = "Invalid instructor selected.";
                        return RedirectToAction(nameof(Details), new { id });
                    }
                }

                classEntity.InstructorUserId = instructorUserId;
                await _classService.UpdateAsync(classEntity);
                TempData["Success"] = "Faculty assigned to class successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        // View courses of a class
        [HttpGet]
        public async Task<IActionResult> Courses(int id)
        {
            var classEntity = await _classService.GetByIdAsync(id);
            if (classEntity == null)
            {
                return NotFound();
            }

            var classCourses = await _classCourseService.GetByClassIdAsync(id);

            ViewBag.Class = classEntity;
            return View(classCourses);
        }
    }
}

