using Microsoft.EntityFrameworkCore;
using SIMS_VER2.Data;
using SIMS_VER2.Models;
using SIMS_VER2.Services.Implementations;
using SIMS_VER2.Tests.Helpers;
using Xunit;

namespace SIMS_VER2.Tests.Services
{
    /// <summary>
    /// Unit tests for StudentService
    /// </summary>
    /// // Author: VO ANH DUC (BD00644)
    public class StudentServiceTests : IDisposable
    {
        private readonly ApplicationDbContext _context;
        private readonly StudentService _studentService;

        public StudentServiceTests()
        {
            _context = TestDbContextFactory.Create();
            _studentService = new StudentService(_context);
        }

        [Fact]
        public async Task GetAllAsync_ReturnsAllStudents()
        {
            // Arrange
            var user1 = new User { Username = "student1", PasswordHash = "hash", Role = Role.Student, Active = true };
            var user2 = new User { Username = "student2", PasswordHash = "hash", Role = Role.Student, Active = true };
            _context.Users.AddRange(user1, user2);
            await _context.SaveChangesAsync();

            var student1 = new Student { StudentCode = "BD00001", FullName = "Student One", UserId = user1.Id, Status = "ACTIVE" };
            var student2 = new Student { StudentCode = "BD00002", FullName = "Student Two", UserId = user2.Id, Status = "ACTIVE" };
            _context.Students.AddRange(student1, student2);
            await _context.SaveChangesAsync();

            // Act
            var result = await _studentService.GetAllAsync();

            // Assert
            Assert.NotNull(result);
            Assert.Equal(2, result.Count());
        }

        [Fact]
        public async Task GetByIdAsync_ExistingStudent_ReturnsStudent()
        {
            // Arrange
            var user = new User { Username = "student1", PasswordHash = "hash", Role = Role.Student, Active = true };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            var student = new Student { StudentCode = "BD00001", FullName = "Test Student", UserId = user.Id, Status = "ACTIVE" };
            _context.Students.Add(student);
            await _context.SaveChangesAsync();

            // Act
            var result = await _studentService.GetByIdAsync(student.Id);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(student.Id, result.Id);
            Assert.Equal("Test Student", result.FullName);
            Assert.NotNull(result.User);
        }

        [Fact]
        public async Task GetByIdAsync_NonExistentStudent_ReturnsNull()
        {
            // Act
            var result = await _studentService.GetByIdAsync(999);

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public async Task GetByStudentCodeAsync_ExistingCode_ReturnsStudent()
        {
            // Arrange
            var user = new User { Username = "student1", PasswordHash = "hash", Role = Role.Student, Active = true };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            var student = new Student { StudentCode = "BD00001", FullName = "Test Student", UserId = user.Id, Status = "ACTIVE" };
            _context.Students.Add(student);
            await _context.SaveChangesAsync();

            // Act
            var result = await _studentService.GetByStudentCodeAsync("BD00001");

            // Assert
            Assert.NotNull(result);
            Assert.Equal("BD00001", result.StudentCode);
            Assert.Equal("Test Student", result.FullName);
        }

        [Fact]
        public async Task GetByStudentCodeAsync_NonExistentCode_ReturnsNull()
        {
            // Act
            var result = await _studentService.GetByStudentCodeAsync("BD99999");

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public async Task GetByUserIdAsync_ExistingUserId_ReturnsStudent()
        {
            // Arrange
            var user = new User { Username = "student1", PasswordHash = "hash", Role = Role.Student, Active = true };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            var student = new Student { StudentCode = "BD00001", FullName = "Test Student", UserId = user.Id, Status = "ACTIVE" };
            _context.Students.Add(student);
            await _context.SaveChangesAsync();

            // Act
            var result = await _studentService.GetByUserIdAsync(user.Id);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(user.Id, result.UserId);
            Assert.NotNull(result.User);
        }

        [Fact]
        public async Task CreateAsync_ValidStudent_CreatesStudent()
        {
            // Arrange
            var student = new Student
            {
                StudentCode = "BD00001",
                FullName = "New Student",
                Email = "newstudent@test.com",
                Phone = "1234567890",
                Status = "ACTIVE"
            };

            // Act
            var result = await _studentService.CreateAsync(student);

            // Assert
            Assert.NotNull(result);
            Assert.True(result.Id > 0);
            Assert.Equal("New Student", result.FullName);
            
            var savedStudent = await _context.Students.FindAsync(result.Id);
            Assert.NotNull(savedStudent);
        }

        [Fact]
        public async Task CreateAsync_EmptyStudentCode_GeneratesCode()
        {
            // Arrange
            var student = new Student
            {
                StudentCode = "",
                FullName = "New Student",
                Status = "ACTIVE"
            };

            // Act
            var result = await _studentService.CreateAsync(student);

            // Assert
            Assert.NotNull(result);
            Assert.True(result.StudentCode.StartsWith("BD"));
            Assert.Equal(7, result.StudentCode.Length); // BD + 5 digits
        }

        [Fact]
        public async Task UpdateAsync_ExistingStudent_UpdatesStudent()
        {
            // Arrange
            var student = new Student
            {
                StudentCode = "BD00001",
                FullName = "Original Name",
                Email = "original@test.com",
                Status = "ACTIVE"
            };
            _context.Students.Add(student);
            await _context.SaveChangesAsync();

            student.FullName = "Updated Name";
            student.Email = "updated@test.com";
            student.Phone = "9876543210";

            // Act
            var result = await _studentService.UpdateAsync(student);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("Updated Name", result.FullName);
            Assert.Equal("updated@test.com", result.Email);
            Assert.Equal("9876543210", result.Phone);
        }

        [Fact]
        public async Task UpdateAsync_NonExistentStudent_ThrowsException()
        {
            // Arrange
            var student = new Student
            {
                Id = 999,
                StudentCode = "BD00001",
                FullName = "Non-existent",
                Status = "ACTIVE"
            };

            // Act & Assert
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => _studentService.UpdateAsync(student));
        }

        [Fact]
        public async Task DeleteAsync_ExistingStudent_DeletesStudent()
        {
            // Arrange
            var student = new Student
            {
                StudentCode = "BD00001",
                FullName = "To Be Deleted",
                Status = "ACTIVE"
            };
            _context.Students.Add(student);
            await _context.SaveChangesAsync();
            var studentId = student.Id;

            // Act
            var result = await _studentService.DeleteAsync(studentId);

            // Assert
            Assert.True(result);
            var deletedStudent = await _context.Students.FindAsync(studentId);
            Assert.Null(deletedStudent);
        }

        [Fact]
        public async Task DeleteAsync_NonExistentStudent_ReturnsFalse()
        {
            // Act
            var result = await _studentService.DeleteAsync(999);

            // Assert
            Assert.False(result);
        }

        [Fact]
        public async Task GenerateNextStudentCodeAsync_NoExistingStudents_ReturnsBD00001()
        {
            // Act
            var result = await _studentService.GenerateNextStudentCodeAsync();

            // Assert
            Assert.Equal("BD00001", result);
        }

        [Fact]
        public async Task GenerateNextStudentCodeAsync_WithExistingStudents_ReturnsNextCode()
        {
            // Arrange
            var student1 = new Student { StudentCode = "BD00001", FullName = "Student 1", Status = "ACTIVE" };
            var student2 = new Student { StudentCode = "BD00002", FullName = "Student 2", Status = "ACTIVE" };
            _context.Students.AddRange(student1, student2);
            await _context.SaveChangesAsync();

            // Act
            var result = await _studentService.GenerateNextStudentCodeAsync();

            // Assert
            Assert.Equal("BD00003", result);
        }

        public void Dispose()
        {
            _context?.Dispose();
        }
    }
}

