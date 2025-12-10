using Microsoft.EntityFrameworkCore;
using SIMS_VER2.Data;
using SIMS_VER2.Models;

namespace SIMS_VER2.Services.Implementations
{
    public class ClassEnrollmentService : IClassEnrollmentService
    {
        private readonly ApplicationDbContext _context;

        public ClassEnrollmentService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<ClassEnrollment>> GetByClassIdAsync(int classId)
        {
            return await _context.ClassEnrollments
                .Include(ce => ce.Student)
                .Include(ce => ce.Class)
                .Include(ce => ce.CourseGrades)
                    .ThenInclude(cg => cg.Course)
                .Where(ce => ce.ClassId == classId)
                .OrderBy(ce => ce.Student.StudentCode)
                .ToListAsync();
        }

        public async Task<IEnumerable<ClassEnrollment>> GetByStudentIdAsync(int studentId)
        {
            return await _context.ClassEnrollments
                .Include(ce => ce.Class)
                    .ThenInclude(c => c.Instructor)
                .Include(ce => ce.Class)
                    .ThenInclude(c => c.ClassCourses)
                        .ThenInclude(cc => cc.Course)
                .Include(ce => ce.CourseGrades)
                    .ThenInclude(cg => cg.Course)
                .Where(ce => ce.StudentId == studentId)
                .OrderByDescending(ce => ce.Class.Year)
                .ThenByDescending(ce => ce.Class.Semester)
                .ToListAsync();
        }

        public async Task<ClassEnrollment?> GetByIdAsync(int id)
        {
            return await _context.ClassEnrollments
                .Include(ce => ce.Student)
                .Include(ce => ce.Class)
                .Include(ce => ce.CourseGrades)
                    .ThenInclude(cg => cg.Course)
                .FirstOrDefaultAsync(ce => ce.Id == id);
        }

        public async Task<ClassEnrollment?> GetByClassAndStudentAsync(int classId, int studentId)
        {
            return await _context.ClassEnrollments
                .Include(ce => ce.Student)
                .Include(ce => ce.Class)
                .Include(ce => ce.CourseGrades)
                    .ThenInclude(cg => cg.Course)
                .FirstOrDefaultAsync(ce => ce.ClassId == classId && ce.StudentId == studentId);
        }

        public async Task<ClassEnrollment> EnrollStudentAsync(int classId, int studentId)
        {
            // Check if already enrolled
            var existing = await GetByClassAndStudentAsync(classId, studentId);
            if (existing != null)
                throw new InvalidOperationException("Student is already enrolled in this class.");

            // Validate class exists and check capacity
            var classEntity = await _context.Classes
                .Include(c => c.ClassEnrollments)
                .FirstOrDefaultAsync(c => c.Id == classId);

            if (classEntity == null)
                throw new InvalidOperationException("Class not found.");

            if (classEntity.ClassEnrollments.Count >= classEntity.MaxStudents)
                throw new InvalidOperationException("Class is full. Cannot enroll more students.");

            if (classEntity.Status != "OPEN" && classEntity.Status != "ONGOING")
                throw new InvalidOperationException("Class is not open for enrollment.");

            // Validate student exists
            var student = await _context.Students.FindAsync(studentId);
            if (student == null)
                throw new InvalidOperationException("Student not found.");

            var enrollment = new ClassEnrollment
            {
                ClassId = classId,
                StudentId = studentId,
                Status = "ENROLLED",
                EnrollmentDate = DateTime.Now
            };

            _context.ClassEnrollments.Add(enrollment);
            await _context.SaveChangesAsync();

            return await GetByIdAsync(enrollment.Id) ?? enrollment;
        }

        public async Task<bool> RemoveStudentAsync(int classId, int studentId)
        {
            var enrollment = await GetByClassAndStudentAsync(classId, studentId);
            if (enrollment == null)
                return false;

            // Check if student has grades
            if (enrollment.CourseGrades.Any())
                throw new InvalidOperationException("Cannot remove student that has grades. Please remove grades first.");

            _context.ClassEnrollments.Remove(enrollment);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> CanEnrollAsync(int classId, int studentId)
        {
            // Check if already enrolled
            var existing = await GetByClassAndStudentAsync(classId, studentId);
            if (existing != null)
                return false;

            // Check class capacity
            var classEntity = await _context.Classes
                .Include(c => c.ClassEnrollments)
                .FirstOrDefaultAsync(c => c.Id == classId);

            if (classEntity == null)
                return false;

            if (classEntity.ClassEnrollments.Count >= classEntity.MaxStudents)
                return false;

            if (classEntity.Status != "OPEN" && classEntity.Status != "ONGOING")
                return false;

            return true;
        }

        public async Task<int> GetEnrollmentCountAsync(int classId)
        {
            return await _context.ClassEnrollments
                .CountAsync(ce => ce.ClassId == classId && ce.Status == "ENROLLED");
        }
    }
}

