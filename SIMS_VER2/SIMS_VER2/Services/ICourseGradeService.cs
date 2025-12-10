using SIMS_VER2.Models;

namespace SIMS_VER2.Services
{
    public interface ICourseGradeService
    {
        Task<IEnumerable<CourseGrade>> GetByClassEnrollmentIdAsync(int classEnrollmentId);
        Task<IEnumerable<CourseGrade>> GetByStudentAndClassAsync(int studentId, int classId);
        Task<CourseGrade?> GetByIdAsync(int id);
        Task<CourseGrade?> GetByEnrollmentAndCourseAsync(int classEnrollmentId, int courseId);
        Task<CourseGrade> CreateOrUpdateGradeAsync(int classEnrollmentId, int courseId, decimal? grade, string? notes = null);
        Task<bool> DeleteGradeAsync(int id);
        Task<decimal?> CalculateAverageGradeAsync(int classEnrollmentId);
    }
}

