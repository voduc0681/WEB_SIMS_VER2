using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SIMS_VER2.Data;
using SIMS_VER2.Models;
using SIMS_VER2.Models.ViewModels;
using System.Security.Cryptography;
using System.Text;

namespace SIMS_VER2.Services.Implementations
{
    public class UserService : IUserService
    {
        private readonly ApplicationDbContext _context;

        public UserService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<User?> ValidateUserAsync(string username, string password)
        {
            // Case-insensitive username comparison
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Username.ToLower() == username.ToLower() && u.Active);

            if (user == null)
                return null;

            var passwordHash = HashPassword(password);
            
            // Trim and compare hashes (handle any whitespace issues)
            var dbHash = user.PasswordHash?.Trim();
            var computedHash = passwordHash.Trim();
            
            if (dbHash != computedHash)
            {
                // Hash mismatch - return null
                return null;
            }

            return user;
        }

        public async Task<User?> GetByIdAsync(int id)
        {
            return await _context.Users.FindAsync(id);
        }

        public async Task<User?> GetByUsernameAsync(string username)
        {
            // Case-insensitive username comparison
            return await _context.Users
                .FirstOrDefaultAsync(u => u.Username.ToLower() == username.ToLower());
        }

        public async Task<bool> RegisterStudentAsync(RegisterViewModel model)
        {
            // Use execution strategy to support retry with transactions
            var strategy = _context.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync(async () =>
            {
                // Use transaction to ensure data integrity
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    // Validate input
                    if (string.IsNullOrWhiteSpace(model.Username) || model.Username.Trim().Length < 3)
                        return false;

                    if (string.IsNullOrWhiteSpace(model.FullName) || model.FullName.Trim().Length < 2)
                        return false;

                    // Check if username exists (case-insensitive)
                    if (await UsernameExistsAsync(model.Username))
                        return false;

                    // Automatically generate StudentCode first (before creating user)
                    // This ensures we have a valid code before committing
                    var studentCode = await GenerateNextStudentCodeAsync();
                    
                    // Double-check StudentCode doesn't exist (race condition protection)
                    var existingStudent = await _context.Students
                        .FirstOrDefaultAsync(s => s.StudentCode == studentCode);
                    
                    if (existingStudent != null)
                    {
                        // If code exists, generate next one
                        studentCode = await GenerateNextStudentCodeAsync();
                        // Check again (should be safe now, but double-check)
                        existingStudent = await _context.Students
                            .FirstOrDefaultAsync(s => s.StudentCode == studentCode);
                        if (existingStudent != null)
                        {
                            // Still exists - something wrong, return false
                            return false;
                        }
                    }

                    // Create user
                    var user = new User
                    {
                        Username = model.Username.Trim(),
                        PasswordHash = HashPassword(model.Password),
                        Role = Role.Student,
                        Active = true
                    };

                    _context.Users.Add(user);
                    await _context.SaveChangesAsync();

                    // Create student with generated code
                    var student = new Student
                    {
                        StudentCode = studentCode,
                        FullName = model.FullName.Trim(),
                        Status = "ACTIVE",
                        UserId = user.Id
                    };

                    _context.Students.Add(student);
                    await _context.SaveChangesAsync();

                    // Commit transaction
                    await transaction.CommitAsync();
                    return true;
                }
                catch (DbUpdateException ex)
                {
                    // Handle database constraint violations
                    await transaction.RollbackAsync();
                    
                    // Check for specific constraint violations
                    var errorMessage = ex.InnerException?.Message ?? ex.Message;
                    
                    // Username already exists
                    if (errorMessage.Contains("IX_Users_Username") || 
                        errorMessage.Contains("UNIQUE KEY constraint") ||
                        errorMessage.Contains("duplicate key"))
                    {
                        return false;
                    }
                    
                    // Log for debugging
                    System.Diagnostics.Debug.WriteLine($"Registration DbUpdateException: {errorMessage}");
                    return false;
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    // Log for debugging
                    System.Diagnostics.Debug.WriteLine($"Registration Exception: {ex.Message}");
                    System.Diagnostics.Debug.WriteLine($"Stack Trace: {ex.StackTrace}");
                    throw; // Re-throw to let controller handle it
                }
            });
        }

        private async Task<string> GenerateNextStudentCodeAsync()
        {
            try
            {
                // Get the last student code that starts with "BD"
                var lastStudent = await _context.Students
                    .Where(s => s.StudentCode != null && s.StudentCode.StartsWith("BD"))
                    .OrderByDescending(s => s.StudentCode)
                    .FirstOrDefaultAsync();

                int nextNumber = 1;

                if (lastStudent != null && !string.IsNullOrEmpty(lastStudent.StudentCode))
                {
                    var lastCode = lastStudent.StudentCode.Trim().ToUpper();
                    if (lastCode.Length >= 7 && lastCode.StartsWith("BD")) // BD + 5 digits = 7 characters
                    {
                        var numberPart = lastCode.Substring(2); // Skip "BD" prefix
                        if (int.TryParse(numberPart, out var n) && n > 0)
                        {
                            nextNumber = n + 1;
                        }
                    }
                }

                // Zero-pad to 5 digits: BD00001, BD00002, etc.
                var newCode = $"BD{nextNumber:D5}";
                
                // Final safety check - ensure code doesn't exist
                var exists = await _context.Students
                    .AnyAsync(s => s.StudentCode == newCode);
                
                if (exists)
                {
                    // If exists, try next number
                    nextNumber++;
                    newCode = $"BD{nextNumber:D5}";
                }
                
                return newCode;
            }
            catch (Exception ex)
            {
                // Fallback: return a code based on current timestamp if query fails
                System.Diagnostics.Debug.WriteLine($"GenerateNextStudentCodeAsync error: {ex.Message}");
                var fallbackNumber = (int)(DateTime.Now.Ticks % 99999) + 1;
                return $"BD{fallbackNumber:D5}";
            }
        }

        public async Task<bool> UsernameExistsAsync(string username)
        {
            // Case-insensitive username check
            return await _context.Users
                .AnyAsync(u => u.Username.ToLower() == username.ToLower());
        }

        public async Task<User> CreateFacultyAsync(string username, string password)
        {
            // Check if username exists
            if (await UsernameExistsAsync(username))
            {
                throw new InvalidOperationException("Username already exists.");
            }

            var user = new User
            {
                Username = username.Trim(),
                PasswordHash = HashPassword(password),
                Role = Role.Faculty,
                Active = true
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            return user;
        }

        public async Task<bool> UpdateUserAsync(User user)
        {
            var existingUser = await _context.Users.FindAsync(user.Id);
            if (existingUser == null)
                return false;

            // Check if username is being changed and if new username already exists
            if (user.Username != existingUser.Username)
            {
                if (await UsernameExistsAsync(user.Username))
                {
                    throw new InvalidOperationException("Username already exists.");
                }
                existingUser.Username = user.Username.Trim();
            }

            existingUser.Active = user.Active;
            existingUser.Role = user.Role;

            _context.Users.Update(existingUser);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> UpdatePasswordAsync(int userId, string newPassword)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null)
                return false;

            user.PasswordHash = HashPassword(newPassword);
            _context.Users.Update(user);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<IEnumerable<User>> GetAllFacultyAsync()
        {
            return await _context.Users
                .Where(u => u.Role == Role.Faculty)
                .OrderBy(u => u.Username)
                .ToListAsync();
        }

        public async Task<IEnumerable<User>> GetAllUsersAsync()
        {
            return await _context.Users
                .OrderBy(u => u.Role)
                .ThenBy(u => u.Username)
                .ToListAsync();
        }

        public async Task<bool> DeleteUserAsync(int userId)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null)
                return false;

            // Check if user is linked to any course offerings as instructor
            var hasOfferings = await _context.CourseOfferings
                .AnyAsync(co => co.InstructorUserId == userId);

            if (hasOfferings)
            {
                // Instead of deleting, deactivate the user
                user.Active = false;
                _context.Users.Update(user);
                await _context.SaveChangesAsync();
                return true;
            }

            // If no course offerings, can safely delete
            _context.Users.Remove(user);
            await _context.SaveChangesAsync();
            return true;
        }

        private string HashPassword(string password)
        {
            using var sha256 = SHA256.Create();
            var bytes = Encoding.UTF8.GetBytes(password);
            var hash = sha256.ComputeHash(bytes);
            return Convert.ToBase64String(hash);
        }
    }
}

