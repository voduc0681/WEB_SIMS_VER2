using Microsoft.EntityFrameworkCore;
using SIMS_VER2.Data;
using SIMS_VER2.Models;

namespace SIMS_VER2.Services.Implementations
{
    public class ClassService : IClassService
    {
        private readonly ApplicationDbContext _context;

        public ClassService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Class>> GetAllAsync()
        {
            return await _context.Classes
                .Include(c => c.Instructor)
                .Include(c => c.ClassCourses)
                    .ThenInclude(cc => cc.Course)
                .Include(c => c.ClassEnrollments)
                    .ThenInclude(ce => ce.Student)
                .OrderByDescending(c => c.Year)
                .ThenByDescending(c => c.Semester)
                .ToListAsync();
        }

        public async Task<Class?> GetByIdAsync(int id)
        {
            return await _context.Classes
                .Include(c => c.Instructor)
                .FirstOrDefaultAsync(c => c.Id == id);
        }

        public async Task<Class?> GetByIdWithDetailsAsync(int id)
        {
            return await _context.Classes
                .Include(c => c.Instructor)
                .Include(c => c.ClassCourses)
                    .ThenInclude(cc => cc.Course)
                .Include(c => c.ClassCourses)
                    .ThenInclude(cc => cc.Instructor)
                .Include(c => c.ClassEnrollments)
                    .ThenInclude(ce => ce.Student)
                .Include(c => c.ClassEnrollments)
                    .ThenInclude(ce => ce.CourseGrades)
                        .ThenInclude(cg => cg.Course)
                .FirstOrDefaultAsync(c => c.Id == id);
        }

        public async Task<Class> CreateAsync(Class classEntity)
        {
            // Check for duplicate ClassCode + Semester + Year combination
            var existing = await _context.Classes
                .FirstOrDefaultAsync(c => c.ClassCode == classEntity.ClassCode && 
                                         c.Semester == classEntity.Semester && 
                                         c.Year == classEntity.Year);
            
            if (existing != null)
            {
                throw new InvalidOperationException(
                    $"A class with ClassCode '{classEntity.ClassCode}', Semester '{classEntity.Semester}', and Year '{classEntity.Year}' already exists. " +
                    "Please use a different ClassCode or change the Semester/Year combination.");
            }

            // Validate required fields
            if (string.IsNullOrWhiteSpace(classEntity.ClassCode))
                throw new InvalidOperationException("ClassCode is required.");
            
            if (string.IsNullOrWhiteSpace(classEntity.ClassName))
                throw new InvalidOperationException("ClassName is required.");
            
            if (string.IsNullOrWhiteSpace(classEntity.Semester))
                throw new InvalidOperationException("Semester is required.");
            
            if (classEntity.Year < 2020 || classEntity.Year > 2100)
                throw new InvalidOperationException("Year must be between 2020 and 2100.");
            
            if (classEntity.MaxStudents < 1 || classEntity.MaxStudents > 1000)
                throw new InvalidOperationException("MaxStudents must be between 1 and 1000.");

            // Validate InstructorUserId if provided
            if (classEntity.InstructorUserId.HasValue)
            {
                var instructorExists = await _context.Users
                    .AnyAsync(u => u.Id == classEntity.InstructorUserId.Value && 
                                  u.Role == Role.Faculty && 
                                  u.Active);
                if (!instructorExists)
                {
                    throw new InvalidOperationException("Invalid instructor selected. The instructor does not exist or is not active.");
                }
            }

            // Set default Status if not provided
            if (string.IsNullOrWhiteSpace(classEntity.Status))
            {
                classEntity.Status = "OPEN";
            }

            _context.Classes.Add(classEntity);
            await _context.SaveChangesAsync();
            return classEntity;
        }

        public async Task<Class> UpdateAsync(Class classEntity)
        {
            _context.Classes.Update(classEntity);
            await _context.SaveChangesAsync();
            return classEntity;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var classEntity = await _context.Classes
                .Include(c => c.ClassCourses)
                .Include(c => c.ClassEnrollments)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (classEntity == null)
                return false;

            // Check if class has enrollments
            if (classEntity.ClassEnrollments.Any())
                throw new InvalidOperationException("Cannot delete class that has student enrollments.");

            // Check if class has courses
            if (classEntity.ClassCourses.Any())
                throw new InvalidOperationException("Cannot delete class that has assigned courses. Please remove courses first.");

            _context.Classes.Remove(classEntity);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<IEnumerable<Class>> GetByInstructorAsync(int instructorUserId)
        {
            return await _context.Classes
                .Include(c => c.ClassCourses)
                    .ThenInclude(cc => cc.Course)
                .Include(c => c.ClassEnrollments)
                .Where(c => c.InstructorUserId == instructorUserId)
                .OrderByDescending(c => c.Year)
                .ThenByDescending(c => c.Semester)
                .ToListAsync();
        }

        public async Task<IEnumerable<Class>> GetByStudentAsync(int studentId)
        {
            return await _context.Classes
                .Include(c => c.Instructor)
                .Include(c => c.ClassCourses)
                    .ThenInclude(cc => cc.Course)
                .Where(c => c.ClassEnrollments.Any(ce => ce.StudentId == studentId))
                .OrderByDescending(c => c.Year)
                .ThenByDescending(c => c.Semester)
                .ToListAsync();
        }

        public async Task<bool> CanAssignFacultyAsync(int classId)
        {
            var classEntity = await _context.Classes
                .Include(c => c.ClassCourses)
                .Include(c => c.ClassEnrollments)
                .FirstOrDefaultAsync(c => c.Id == classId);

            if (classEntity == null)
                return false;

            // Can assign faculty only if class has at least one course and one student
            return classEntity.ClassCourses.Any() && classEntity.ClassEnrollments.Any();
        }

        public async Task<bool> HasCoursesAsync(int classId)
        {
            return await _context.ClassCourses
                .AnyAsync(cc => cc.ClassId == classId);
        }

        public async Task<bool> HasStudentsAsync(int classId)
        {
            return await _context.ClassEnrollments
                .AnyAsync(ce => ce.ClassId == classId);
        }
    }
}

