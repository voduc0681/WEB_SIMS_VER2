using SIMS_VER2.Models;

namespace SIMS_VER2.Services
{
    public interface IClassCourseService
    {
        Task<IEnumerable<ClassCourse>> GetByClassIdAsync(int classId);
        Task<IEnumerable<ClassCourse>> GetByCourseIdAsync(int courseId);
        Task<ClassCourse?> GetByIdAsync(int id);
        Task<ClassCourse> AssignCourseToClassAsync(int classId, int courseId, int? instructorUserId = null);
        Task<bool> RemoveCourseFromClassAsync(int classId, int courseId);
        Task<bool> IsCourseAssignedToClassAsync(int classId, int courseId);
        Task<ClassCourse?> UpdateInstructorAsync(int classId, int courseId, int? instructorUserId);
    }
}

