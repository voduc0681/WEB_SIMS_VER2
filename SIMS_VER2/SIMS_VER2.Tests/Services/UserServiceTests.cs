using Microsoft.EntityFrameworkCore;
using SIMS_VER2.Data;
using SIMS_VER2.Models;
using SIMS_VER2.Models.ViewModels;
using SIMS_VER2.Services.Implementations;
using SIMS_VER2.Tests.Helpers;
using Xunit;

namespace SIMS_VER2.Tests.Services
{
    /// <summary>
    /// Unit tests for UserService
    /// </summary>
    public class UserServiceTests : IDisposable
    {
        private readonly ApplicationDbContext _context;
        private readonly UserService _userService;

        public UserServiceTests()
        {
            _context = TestDbContextFactory.Create();
            _userService = new UserService(_context);
        }

        [Fact]
        public async Task ValidateUserAsync_ValidCredentials_ReturnsUser()
        {
            // Arrange
            var password = "TestPassword123";
            var user = new User
            {
                Username = "testuser",
                PasswordHash = HashPassword(password),
                Role = Role.Student,
                Active = true
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            // Act
            var result = await _userService.ValidateUserAsync("testuser", password);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("testuser", result.Username);
            Assert.Equal(Role.Student, result.Role);
        }

        [Fact]
        public async Task ValidateUserAsync_InvalidPassword_ReturnsNull()
        {
            // Arrange
            var user = new User
            {
                Username = "testuser",
                PasswordHash = HashPassword("CorrectPassword"),
                Role = Role.Student,
                Active = true
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            // Act
            var result = await _userService.ValidateUserAsync("testuser", "WrongPassword");

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public async Task ValidateUserAsync_NonExistentUser_ReturnsNull()
        {
            // Act
            var result = await _userService.ValidateUserAsync("nonexistent", "password");

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public async Task ValidateUserAsync_InactiveUser_ReturnsNull()
        {
            // Arrange
            var user = new User
            {
                Username = "inactiveuser",
                PasswordHash = HashPassword("password"),
                Role = Role.Student,
                Active = false
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            // Act
            var result = await _userService.ValidateUserAsync("inactiveuser", "password");

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public async Task ValidateUserAsync_CaseInsensitiveUsername_ReturnsUser()
        {
            // Arrange
            var password = "TestPassword123";
            var user = new User
            {
                Username = "TestUser",
                PasswordHash = HashPassword(password),
                Role = Role.Student,
                Active = true
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            // Act
            var result = await _userService.ValidateUserAsync("testuser", password);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("TestUser", result.Username);
        }

        [Fact]
        public async Task GetByIdAsync_ExistingUser_ReturnsUser()
        {
            // Arrange
            var user = new User
            {
                Username = "testuser",
                PasswordHash = HashPassword("password"),
                Role = Role.Student,
                Active = true
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            // Act
            var result = await _userService.GetByIdAsync(user.Id);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(user.Id, result.Id);
            Assert.Equal("testuser", result.Username);
        }

        [Fact]
        public async Task GetByIdAsync_NonExistentUser_ReturnsNull()
        {
            // Act
            var result = await _userService.GetByIdAsync(999);

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public async Task UsernameExistsAsync_ExistingUsername_ReturnsTrue()
        {
            // Arrange
            var user = new User
            {
                Username = "existinguser",
                PasswordHash = HashPassword("password"),
                Role = Role.Student,
                Active = true
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            // Act
            var result = await _userService.UsernameExistsAsync("existinguser");

            // Assert
            Assert.True(result);
        }

        [Fact]
        public async Task UsernameExistsAsync_NonExistentUsername_ReturnsFalse()
        {
            // Act
            var result = await _userService.UsernameExistsAsync("nonexistent");

            // Assert
            Assert.False(result);
        }

        [Fact]
        public async Task UsernameExistsAsync_CaseInsensitive_ReturnsTrue()
        {
            // Arrange
            var user = new User
            {
                Username = "TestUser",
                PasswordHash = HashPassword("password"),
                Role = Role.Student,
                Active = true
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            // Act
            var result = await _userService.UsernameExistsAsync("testuser");

            // Assert
            Assert.True(result);
        }

        [Fact]
        public async Task RegisterStudentAsync_ValidData_CreatesUserAndStudent()
        {
            // Arrange
            var model = new RegisterViewModel
            {
                Username = "newstudent",
                Password = "Password123",
                ConfirmPassword = "Password123",
                FullName = "New Student"
            };

            // Act
            var result = await _userService.RegisterStudentAsync(model);

            // Assert
            Assert.True(result);
            
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == "newstudent");
            Assert.NotNull(user);
            Assert.Equal(Role.Student, user.Role);
            Assert.True(user.Active);

            var student = await _context.Students.FirstOrDefaultAsync(s => s.UserId == user.Id);
            Assert.NotNull(student);
            Assert.Equal("New Student", student.FullName);
            Assert.True(student.StudentCode.StartsWith("BD"));
        }

        [Fact]
        public async Task RegisterStudentAsync_DuplicateUsername_ReturnsFalse()
        {
            // Arrange
            var existingUser = new User
            {
                Username = "existinguser",
                PasswordHash = HashPassword("password"),
                Role = Role.Student,
                Active = true
            };
            _context.Users.Add(existingUser);
            await _context.SaveChangesAsync();

            var model = new RegisterViewModel
            {
                Username = "existinguser",
                Password = "Password123",
                ConfirmPassword = "Password123",
                FullName = "New Student"
            };

            // Act
            var result = await _userService.RegisterStudentAsync(model);

            // Assert
            Assert.False(result);
        }

        [Fact]
        public async Task RegisterStudentAsync_InvalidUsername_ReturnsFalse()
        {
            // Arrange
            var model = new RegisterViewModel
            {
                Username = "ab", // Too short
                Password = "Password123",
                ConfirmPassword = "Password123",
                FullName = "New Student"
            };

            // Act
            var result = await _userService.RegisterStudentAsync(model);

            // Assert
            Assert.False(result);
        }

        [Fact]
        public async Task CreateFacultyAsync_ValidData_CreatesFaculty()
        {
            // Act
            var result = await _userService.CreateFacultyAsync("faculty1", "Password123");

            // Assert
            Assert.NotNull(result);
            Assert.Equal("faculty1", result.Username);
            Assert.Equal(Role.Faculty, result.Role);
            Assert.True(result.Active);
        }

        [Fact]
        public async Task CreateFacultyAsync_DuplicateUsername_ThrowsException()
        {
            // Arrange
            var existingUser = new User
            {
                Username = "faculty1",
                PasswordHash = HashPassword("password"),
                Role = Role.Faculty,
                Active = true
            };
            _context.Users.Add(existingUser);
            await _context.SaveChangesAsync();

            // Act & Assert
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => _userService.CreateFacultyAsync("faculty1", "Password123"));
        }

        [Fact]
        public async Task UpdatePasswordAsync_ExistingUser_UpdatesPassword()
        {
            // Arrange
            var oldPassword = "OldPassword123";
            var newPassword = "NewPassword123";
            var user = new User
            {
                Username = "testuser",
                PasswordHash = HashPassword(oldPassword),
                Role = Role.Student,
                Active = true
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            // Act
            var result = await _userService.UpdatePasswordAsync(user.Id, newPassword);

            // Assert
            Assert.True(result);
            
            var updatedUser = await _context.Users.FindAsync(user.Id);
            Assert.NotNull(updatedUser);
            Assert.Equal(HashPassword(newPassword), updatedUser.PasswordHash);
        }

        [Fact]
        public async Task UpdatePasswordAsync_NonExistentUser_ReturnsFalse()
        {
            // Act
            var result = await _userService.UpdatePasswordAsync(999, "NewPassword");

            // Assert
            Assert.False(result);
        }

        // Helper method to hash password (same as UserService)
        private string HashPassword(string password)
        {
            using var sha256 = System.Security.Cryptography.SHA256.Create();
            var bytes = System.Text.Encoding.UTF8.GetBytes(password);
            var hash = sha256.ComputeHash(bytes);
            return Convert.ToBase64String(hash);
        }

        public void Dispose()
        {
            _context?.Dispose();
        }
    }
}

