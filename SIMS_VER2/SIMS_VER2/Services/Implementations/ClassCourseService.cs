using Microsoft.EntityFrameworkCore;
using SIMS_VER2.Data;
using SIMS_VER2.Models;

namespace SIMS_VER2.Services.Implementations
{
    public class ClassCourseService : IClassCourseService
    {
        private readonly ApplicationDbContext _context;

        public ClassCourseService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<ClassCourse>> GetByClassIdAsync(int classId)
        {
            return await _context.ClassCourses
                .Include(cc => cc.Course)
                .Include(cc => cc.Instructor)
                .Where(cc => cc.ClassId == classId)
                .OrderBy(cc => cc.Course.CourseCode)
                .ToListAsync();
        }

        public async Task<IEnumerable<ClassCourse>> GetByCourseIdAsync(int courseId)
        {
            return await _context.ClassCourses
                .Include(cc => cc.Class)
                .Include(cc => cc.Instructor)
                .Where(cc => cc.CourseId == courseId)
                .ToListAsync();
        }

        public async Task<ClassCourse?> GetByIdAsync(int id)
        {
            return await _context.ClassCourses
                .Include(cc => cc.Class)
                .Include(cc => cc.Course)
                .Include(cc => cc.Instructor)
                .FirstOrDefaultAsync(cc => cc.Id == id);
        }

        public async Task<ClassCourse> AssignCourseToClassAsync(int classId, int courseId, int? instructorUserId = null)
        {
            // Check if already assigned
            var existing = await _context.ClassCourses
                .FirstOrDefaultAsync(cc => cc.ClassId == classId && cc.CourseId == courseId);

            if (existing != null)
                throw new InvalidOperationException("This course is already assigned to this class.");

            // Validate class exists
            var classEntity = await _context.Classes.FindAsync(classId);
            if (classEntity == null)
                throw new InvalidOperationException("Class not found.");

            // Validate course exists
            var course = await _context.Courses.FindAsync(courseId);
            if (course == null)
                throw new InvalidOperationException("Course not found.");

            // Logical: Check Program matching (if both have Program)
            if (!string.IsNullOrEmpty(classEntity.Program) && 
                !string.IsNullOrEmpty(course.Program) && 
                classEntity.Program != course.Program)
            {
                throw new InvalidOperationException($"Cannot assign course '{course.CourseCode}' (Program: {course.Program}) to class '{classEntity.ClassCode}' (Program: {classEntity.Program}). Programs must match.");
            }

            // Validate instructor if provided
            if (instructorUserId.HasValue)
            {
                var instructor = await _context.Users
                    .FirstOrDefaultAsync(u => u.Id == instructorUserId.Value && u.Role == Role.Faculty && u.Active);
                if (instructor == null)
                    throw new InvalidOperationException("Invalid instructor.");
            }

            var classCourse = new ClassCourse
            {
                ClassId = classId,
                CourseId = courseId,
                InstructorUserId = instructorUserId,
                Status = "ACTIVE"
            };

            _context.ClassCourses.Add(classCourse);
            await _context.SaveChangesAsync();

            return await GetByIdAsync(classCourse.Id) ?? classCourse;
        }

        public async Task<bool> RemoveCourseFromClassAsync(int classId, int courseId)
        {
            var classCourse = await _context.ClassCourses
                .Include(cc => cc.Class)
                    .ThenInclude(c => c.ClassEnrollments)
                        .ThenInclude(ce => ce.CourseGrades)
                .FirstOrDefaultAsync(cc => cc.ClassId == classId && cc.CourseId == courseId);

            if (classCourse == null)
                return false;

            // Check if there are grades for this course in this class
            var hasGrades = classCourse.Class.ClassEnrollments
                .SelectMany(ce => ce.CourseGrades)
                .Any(cg => cg.CourseId == courseId);

            if (hasGrades)
                throw new InvalidOperationException("Cannot remove course that has grades assigned.");

            _context.ClassCourses.Remove(classCourse);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> IsCourseAssignedToClassAsync(int classId, int courseId)
        {
            return await _context.ClassCourses
                .AnyAsync(cc => cc.ClassId == classId && cc.CourseId == courseId);
        }

        public async Task<ClassCourse?> UpdateInstructorAsync(int classId, int courseId, int? instructorUserId)
        {
            var classCourse = await _context.ClassCourses
                .FirstOrDefaultAsync(cc => cc.ClassId == classId && cc.CourseId == courseId);

            if (classCourse == null)
                return null;

            // Validate instructor if provided
            if (instructorUserId.HasValue)
            {
                var instructor = await _context.Users
                    .FirstOrDefaultAsync(u => u.Id == instructorUserId.Value && u.Role == Role.Faculty && u.Active);
                if (instructor == null)
                    throw new InvalidOperationException("Invalid instructor.");
            }

            classCourse.InstructorUserId = instructorUserId;
            await _context.SaveChangesAsync();

            return await GetByIdAsync(classCourse.Id);
        }
    }
}

