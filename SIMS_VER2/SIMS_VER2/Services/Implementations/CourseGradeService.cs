using Microsoft.EntityFrameworkCore;
using SIMS_VER2.Data;
using SIMS_VER2.Models;

namespace SIMS_VER2.Services.Implementations
{
    public class CourseGradeService : ICourseGradeService
    {
        private readonly ApplicationDbContext _context;

        public CourseGradeService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<CourseGrade>> GetByClassEnrollmentIdAsync(int classEnrollmentId)
        {
            return await _context.CourseGrades
                .Include(cg => cg.Course)
                .Include(cg => cg.ClassEnrollment)
                    .ThenInclude(ce => ce.Student)
                .Where(cg => cg.ClassEnrollmentId == classEnrollmentId)
                .OrderBy(cg => cg.Course.CourseCode)
                .ToListAsync();
        }

        public async Task<IEnumerable<CourseGrade>> GetByStudentAndClassAsync(int studentId, int classId)
        {
            var enrollment = await _context.ClassEnrollments
                .FirstOrDefaultAsync(ce => ce.StudentId == studentId && ce.ClassId == classId);

            if (enrollment == null)
                return new List<CourseGrade>();

            return await GetByClassEnrollmentIdAsync(enrollment.Id);
        }

        public async Task<CourseGrade?> GetByIdAsync(int id)
        {
            return await _context.CourseGrades
                .Include(cg => cg.Course)
                .Include(cg => cg.ClassEnrollment)
                    .ThenInclude(ce => ce.Student)
                .Include(cg => cg.ClassEnrollment)
                    .ThenInclude(ce => ce.Class)
                .FirstOrDefaultAsync(cg => cg.Id == id);
        }

        public async Task<CourseGrade?> GetByEnrollmentAndCourseAsync(int classEnrollmentId, int courseId)
        {
            return await _context.CourseGrades
                .Include(cg => cg.Course)
                .Include(cg => cg.ClassEnrollment)
                .FirstOrDefaultAsync(cg => cg.ClassEnrollmentId == classEnrollmentId && cg.CourseId == courseId);
        }

        public async Task<CourseGrade> CreateOrUpdateGradeAsync(int classEnrollmentId, int courseId, decimal? grade, string? notes = null)
        {
            // Validate enrollment exists
            var enrollment = await _context.ClassEnrollments
                .Include(ce => ce.Class)
                    .ThenInclude(c => c.ClassCourses)
                .FirstOrDefaultAsync(ce => ce.Id == classEnrollmentId);

            if (enrollment == null)
                throw new InvalidOperationException("Class enrollment not found.");

            // Validate course is assigned to this class
            var classCourse = enrollment.Class.ClassCourses
                .FirstOrDefault(cc => cc.CourseId == courseId);

            if (classCourse == null)
                throw new InvalidOperationException("Course is not assigned to this class.");

            // Validate grade range
            if (grade.HasValue && (grade < 0 || grade > 10))
                throw new InvalidOperationException("Grade must be between 0 and 10.");

            // Check if grade already exists
            var existingGrade = await GetByEnrollmentAndCourseAsync(classEnrollmentId, courseId);

            if (existingGrade != null)
            {
                // Update existing grade
                existingGrade.Grade = grade;
                existingGrade.Notes = notes;
                existingGrade.GradeDate = DateTime.Now;
                _context.CourseGrades.Update(existingGrade);
                await _context.SaveChangesAsync();
                return existingGrade;
            }
            else
            {
                // Create new grade
                var courseGrade = new CourseGrade
                {
                    ClassEnrollmentId = classEnrollmentId,
                    CourseId = courseId,
                    Grade = grade,
                    Notes = notes,
                    GradeDate = DateTime.Now
                };

                _context.CourseGrades.Add(courseGrade);
                await _context.SaveChangesAsync();
                return courseGrade;
            }
        }

        public async Task<bool> DeleteGradeAsync(int id)
        {
            var grade = await _context.CourseGrades.FindAsync(id);
            if (grade == null)
                return false;

            _context.CourseGrades.Remove(grade);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<decimal?> CalculateAverageGradeAsync(int classEnrollmentId)
        {
            var grades = await _context.CourseGrades
                .Where(cg => cg.ClassEnrollmentId == classEnrollmentId && cg.Grade.HasValue)
                .Select(cg => cg.Grade!.Value)
                .ToListAsync();

            if (!grades.Any())
                return null;

            return grades.Average();
        }
    }
}

