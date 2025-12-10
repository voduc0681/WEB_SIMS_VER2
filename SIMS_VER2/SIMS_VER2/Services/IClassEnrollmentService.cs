using SIMS_VER2.Models;

namespace SIMS_VER2.Services
{
    public interface IClassEnrollmentService
    {
        Task<IEnumerable<ClassEnrollment>> GetByClassIdAsync(int classId);
        Task<IEnumerable<ClassEnrollment>> GetByStudentIdAsync(int studentId);
        Task<ClassEnrollment?> GetByIdAsync(int id);
        Task<ClassEnrollment?> GetByClassAndStudentAsync(int classId, int studentId);
        Task<ClassEnrollment> EnrollStudentAsync(int classId, int studentId);
        Task<bool> RemoveStudentAsync(int classId, int studentId);
        Task<bool> CanEnrollAsync(int classId, int studentId);
        Task<int> GetEnrollmentCountAsync(int classId);
    }
}

