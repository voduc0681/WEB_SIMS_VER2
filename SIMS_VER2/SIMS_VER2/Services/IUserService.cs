using SIMS_VER2.Models;
using SIMS_VER2.Models.ViewModels;

namespace SIMS_VER2.Services
{
    public interface IUserService
    {
        Task<User?> ValidateUserAsync(string username, string password);
        Task<User?> GetByIdAsync(int id);
        Task<User?> GetByUsernameAsync(string username);
        Task<bool> RegisterStudentAsync(RegisterViewModel model);
        Task<bool> UsernameExistsAsync(string username);
        
        // New methods for user management
        Task<User> CreateFacultyAsync(string username, string password);
        Task<bool> UpdateUserAsync(User user);
        Task<bool> UpdatePasswordAsync(int userId, string newPassword);
        Task<bool> DeleteUserAsync(int userId);
        Task<IEnumerable<User>> GetAllFacultyAsync();
        Task<IEnumerable<User>> GetAllUsersAsync();
    }
}




