using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SIMS_VER2.Data;
using SIMS_VER2.Models;
using SIMS_VER2.Services;
using System.Security.Claims;

namespace SIMS_VER2.Controllers
{
    [Authorize(Roles = "Faculty")]
    public class FacultyClassesController : Controller
    {
        private readonly IClassService _classService;
        private readonly IClassEnrollmentService _classEnrollmentService;
        private readonly ICourseGradeService _courseGradeService;
        private readonly IStudentService _studentService;
        private readonly ApplicationDbContext _context;

        public FacultyClassesController(
            IClassService classService,
            IClassEnrollmentService classEnrollmentService,
            ICourseGradeService courseGradeService,
            IStudentService studentService,
            ApplicationDbContext context)
        {
            _classService = classService;
            _classEnrollmentService = classEnrollmentService;
            _courseGradeService = courseGradeService;
            _studentService = studentService;
            _context = context;
        }

        // Faculty views list of assigned classes
        public async Task<IActionResult> MyClasses()
        {
            try
            {
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
                var classes = await _classService.GetByInstructorAsync(userId);
                return View(classes);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"An error occurred: {ex.Message}";
                return RedirectToAction("Dashboard", "FacultyDashboard");
            }
        }

        // Faculty views class details
        [HttpGet]
        public async Task<IActionResult> ClassDetails(int id)
        {
            try
            {
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
                var classEntity = await _classService.GetByIdWithDetailsAsync(id);

                if (classEntity == null)
                {
                    return NotFound();
                }

                // Verify faculty is assigned to this class
                if (classEntity.InstructorUserId != userId)
                {
                    TempData["Error"] = "You don't have permission to view this class.";
                    return RedirectToAction("MyClasses");
                }

                return View(classEntity);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"An error occurred: {ex.Message}";
                return RedirectToAction("MyClasses");
            }
        }

        // Faculty views list of students in class
        [HttpGet]
        public async Task<IActionResult> ClassStudents(int id)
        {
            try
            {
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
                var classEntity = await _classService.GetByIdAsync(id);

                if (classEntity == null)
                {
                    return NotFound();
                }

                // Verify faculty is assigned to this class
                if (classEntity.InstructorUserId != userId)
                {
                    TempData["Error"] = "You don't have permission to view this class.";
                    return RedirectToAction("MyClasses");
                }

                var enrollments = await _classEnrollmentService.GetByClassIdAsync(id);
                var allStudents = await _studentService.GetAllAsync();
                var enrolledStudentIds = enrollments.Select(e => e.StudentId).ToList();
                var availableStudents = allStudents.Where(s => !enrolledStudentIds.Contains(s.Id)).ToList();

                ViewBag.Class = classEntity;
                ViewBag.AvailableStudents = new SelectList(availableStudents, "Id", "FullName");

                return View(enrollments);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"An error occurred: {ex.Message}";
                return RedirectToAction("MyClasses");
            }
        }

        // Faculty adds student to class
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddStudent(int id, int studentId)
        {
            try
            {
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
                var classEntity = await _classService.GetByIdAsync(id);

                if (classEntity == null)
                {
                    return NotFound();
                }

                // Verify faculty is assigned to this class
                if (classEntity.InstructorUserId != userId)
                {
                    TempData["Error"] = "You don't have permission to add students to this class.";
                    return RedirectToAction("ClassStudents", new { id });
                }

                await _classEnrollmentService.EnrollStudentAsync(id, studentId);
                TempData["Success"] = "Student added to class successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction("ClassStudents", new { id });
        }

        // Faculty removes student from class
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveStudent(int id, int studentId)
        {
            try
            {
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
                var classEntity = await _classService.GetByIdAsync(id);

                if (classEntity == null)
                {
                    return NotFound();
                }

                // Verify faculty is assigned to this class
                if (classEntity.InstructorUserId != userId)
                {
                    TempData["Error"] = "You don't have permission to remove students from this class.";
                    return RedirectToAction("ClassStudents", new { id });
                }

                await _classEnrollmentService.RemoveStudentAsync(id, studentId);
                TempData["Success"] = "Student removed from class successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction("ClassStudents", new { id });
        }

        // Faculty views and enters grades for students
        [HttpGet]
        public async Task<IActionResult> StudentGrades(int classId, int studentId)
        {
            try
            {
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
                var classEntity = await _classService.GetByIdWithDetailsAsync(classId);

                if (classEntity == null)
                {
                    return NotFound();
                }

                // Verify faculty is assigned to this class
                if (classEntity.InstructorUserId != userId)
                {
                    TempData["Error"] = "You don't have permission to view this class.";
                    return RedirectToAction("MyClasses");
                }

                // Get enrollment
                var enrollment = await _classEnrollmentService.GetByClassAndStudentAsync(classId, studentId);
                if (enrollment == null)
                {
                    TempData["Error"] = "Student is not enrolled in this class.";
                    return RedirectToAction("ClassStudents", new { id = classId });
                }

                // Get all courses in this class
                var classCourses = await _context.ClassCourses
                    .Include(cc => cc.Course)
                    .Where(cc => cc.ClassId == classId)
                    .ToListAsync();

                // Get existing grades
                var grades = await _courseGradeService.GetByClassEnrollmentIdAsync(enrollment.Id);
                var gradesDict = grades.ToDictionary(g => g.CourseId, g => g);

                ViewBag.Class = classEntity;
                ViewBag.Enrollment = enrollment;
                ViewBag.ClassCourses = classCourses;
                ViewBag.Grades = gradesDict;

                return View();
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"An error occurred: {ex.Message}";
                return RedirectToAction("ClassStudents", new { id = classId });
            }
        }

        // Faculty enters grades for students
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateGrade(int classId, int studentId, int courseId, decimal? grade)
        {
            try
            {
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
                
                // Verify class and faculty permission
                var classEntity = await _classService.GetByIdAsync(classId);
                if (classEntity == null || classEntity.InstructorUserId != userId)
                {
                    TempData["Error"] = "You don't have permission to update grades for this class.";
                    return RedirectToAction("MyClasses");
                }

                // Get enrollment
                var enrollment = await _classEnrollmentService.GetByClassAndStudentAsync(classId, studentId);
                if (enrollment == null)
                {
                    TempData["Error"] = "Student is not enrolled in this class.";
                    return RedirectToAction("ClassStudents", new { id = classId });
                }

                // Update grade
                await _courseGradeService.CreateOrUpdateGradeAsync(enrollment.Id, courseId, grade);
                
                TempData["Success"] = "Grade updated successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error updating grade: {ex.Message}";
            }

            return RedirectToAction("StudentGrades", new { classId, studentId });
        }
    }
}

