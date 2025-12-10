using SIMS_VER2.Models;

namespace SIMS_VER2.Services
{
    public interface IClassService
    {
        Task<IEnumerable<Class>> GetAllAsync();
        Task<Class?> GetByIdAsync(int id);
        Task<Class?> GetByIdWithDetailsAsync(int id);
        Task<Class> CreateAsync(Class classEntity);
        Task<Class> UpdateAsync(Class classEntity);
        Task<bool> DeleteAsync(int id);
        Task<IEnumerable<Class>> GetByInstructorAsync(int instructorUserId);
        Task<IEnumerable<Class>> GetByStudentAsync(int studentId);
        Task<bool> CanAssignFacultyAsync(int classId);
        Task<bool> HasCoursesAsync(int classId);
        Task<bool> HasStudentsAsync(int classId);
    }
}

