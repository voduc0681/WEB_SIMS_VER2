using Microsoft.EntityFrameworkCore;
using SIMS_VER2.Models;
using System.Security.Cryptography;
using System.Text;

namespace SIMS_VER2.Data
{
    public static class DbInitializer
    {
        public static string HashPassword(string password)
        {
            using var sha256 = SHA256.Create();
            var bytes = Encoding.UTF8.GetBytes(password);
            var hash = sha256.ComputeHash(bytes);
            return Convert.ToBase64String(hash);
        }

        public static async Task InitializeAsync(ApplicationDbContext context)
        {
            // Ensure database is created
            await context.Database.EnsureCreatedAsync();

            // Check if data already exists
            if (context.Users.Any())
            {
                // If users exist but classes don't, seed classes
                if (!context.Classes.Any())
                {
                    await SeedClassesAsync(context);
                }
                return; // DB has been seeded
            }

            // Create Admin User
            var adminUser = new User
            {
                Username = "admin",
                PasswordHash = HashPassword("admin123"),
                Role = Role.Admin,
                Active = true
            };
            context.Users.Add(adminUser);

            // Create Faculty Users
            var faculty1 = new User
            {
                Username = "faculty1",
                PasswordHash = HashPassword("faculty123"),
                Role = Role.Faculty,
                Active = true
            };
            var faculty2 = new User
            {
                Username = "faculty2",
                PasswordHash = HashPassword("faculty123"),
                Role = Role.Faculty,
                Active = true
            };
            context.Users.AddRange(faculty1, faculty2);
            await context.SaveChangesAsync();

            // Create Students
            var students = new List<Student>
            {
                new Student
                {
                    StudentCode = "BD00001",
                    FullName = "John Doe",
                    DateOfBirth = new DateTime(2000, 1, 15),
                    Gender = "Male",
                    Email = "john.doe@student.edu",
                    Phone = "0123456789",
                    Address = "123 Main Street",
                    Program = "Computer Science",
                    Intake = "2020",
                    Status = "ACTIVE"
                },
                new Student
                {
                    StudentCode = "BD00002",
                    FullName = "Jane Smith",
                    DateOfBirth = new DateTime(2001, 3, 20),
                    Gender = "Female",
                    Email = "jane.smith@student.edu",
                    Phone = "0987654321",
                    Address = "456 Oak Avenue",
                    Program = "Computer Science",
                    Intake = "2020",
                    Status = "ACTIVE"
                },
                new Student
                {
                    StudentCode = "BD00003",
                    FullName = "Bob Johnson",
                    DateOfBirth = new DateTime(2000, 7, 10),
                    Gender = "Male",
                    Email = "bob.johnson@student.edu",
                    Phone = "0111222333",
                    Address = "789 Pine Road",
                    Program = "Information Technology",
                    Intake = "2021",
                    Status = "ACTIVE"
                },
                new Student
                {
                    StudentCode = "BD00004",
                    FullName = "Alice Williams",
                    DateOfBirth = new DateTime(2001, 11, 5),
                    Gender = "Female",
                    Email = "alice.williams@student.edu",
                    Phone = "0444555666",
                    Address = "321 Elm Street",
                    Program = "Information Technology",
                    Intake = "2021",
                    Status = "ACTIVE"
                },
                new Student
                {
                    StudentCode = "BD00005",
                    FullName = "Charlie Brown",
                    DateOfBirth = new DateTime(2000, 5, 25),
                    Gender = "Male",
                    Email = "charlie.brown@student.edu",
                    Phone = "0777888999",
                    Address = "654 Maple Drive",
                    Program = "Computer Science",
                    Intake = "2020",
                    Status = "ACTIVE"
                }
            };
            context.Students.AddRange(students);
            await context.SaveChangesAsync();

            // Create Student User for first student
            var studentUser = new User
            {
                Username = "student1",
                PasswordHash = HashPassword("student123"),
                Role = Role.Student,
                Active = true
            };
            context.Users.Add(studentUser);
            await context.SaveChangesAsync();

            // Link student to user
            students[0].UserId = studentUser.Id;
            await context.SaveChangesAsync();

            // Create Courses
            var courses = new List<Course>
            {
                new Course
                {
                    CourseCode = "CS101",
                    CourseName = "Introduction to Programming",
                    Description = "Basic programming concepts and fundamentals",
                    Credits = 3,
                    Program = "Computer Science",
                    Type = "CORE"
                },
                new Course
                {
                    CourseCode = "CS201",
                    CourseName = "Data Structures",
                    Description = "Study of data structures and algorithms",
                    Credits = 4,
                    Program = "Computer Science",
                    Type = "CORE"
                },
                new Course
                {
                    CourseCode = "CS301",
                    CourseName = "Database Systems",
                    Description = "Introduction to database design and SQL",
                    Credits = 3,
                    Program = "Computer Science",
                    Type = "CORE"
                },
                new Course
                {
                    CourseCode = "IT101",
                    CourseName = "Web Development",
                    Description = "Fundamentals of web development",
                    Credits = 3,
                    Program = "Information Technology",
                    Type = "CORE"
                },
                new Course
                {
                    CourseCode = "CS401",
                    CourseName = "Software Engineering",
                    Description = "Software development methodologies and practices",
                    Credits = 4,
                    Program = "Computer Science",
                    Type = "CORE"
                }
            };
            context.Courses.AddRange(courses);
            await context.SaveChangesAsync();

            // Create Course Offerings
            var offerings = new List<CourseOffering>
            {
                new CourseOffering
                {
                    CourseId = courses[0].Id, // CS101
                    Semester = "Fall",
                    Year = 2024,
                    ClassCode = "CS101-F24-01",
                    InstructorUserId = faculty1.Id,
                    MaxStudents = 30,
                    Status = "ONGOING"
                },
                new CourseOffering
                {
                    CourseId = courses[1].Id, // CS201
                    Semester = "Fall",
                    Year = 2024,
                    ClassCode = "CS201-F24-01",
                    InstructorUserId = faculty1.Id,
                    MaxStudents = 25,
                    Status = "ONGOING"
                },
                new CourseOffering
                {
                    CourseId = courses[2].Id, // CS301
                    Semester = "Fall",
                    Year = 2024,
                    ClassCode = "CS301-F24-01",
                    InstructorUserId = faculty2.Id,
                    MaxStudents = 30,
                    Status = "ONGOING"
                },
                new CourseOffering
                {
                    CourseId = courses[3].Id, // IT101
                    Semester = "Fall",
                    Year = 2024,
                    ClassCode = "IT101-F24-01",
                    InstructorUserId = faculty2.Id,
                    MaxStudents = 35,
                    Status = "OPEN"
                },
                new CourseOffering
                {
                    CourseId = courses[4].Id, // CS401
                    Semester = "Spring",
                    Year = 2025,
                    ClassCode = "CS401-S25-01",
                    InstructorUserId = faculty1.Id,
                    MaxStudents = 20,
                    Status = "OPEN"
                }
            };
            context.CourseOfferings.AddRange(offerings);
            await context.SaveChangesAsync();

            // Create Enrollments
            var enrollments = new List<Enrollment>
            {
                new Enrollment
                {
                    StudentId = students[0].Id, // John Doe
                    CourseOfferingId = offerings[0].Id, // CS101
                    Status = "ENROLLED",
                    Grade = null
                },
                new Enrollment
                {
                    StudentId = students[0].Id, // John Doe
                    CourseOfferingId = offerings[1].Id, // CS201
                    Status = "ENROLLED",
                    Grade = null
                },
                new Enrollment
                {
                    StudentId = students[1].Id, // Jane Smith
                    CourseOfferingId = offerings[0].Id, // CS101
                    Status = "ENROLLED",
                    Grade = null
                },
                new Enrollment
                {
                    StudentId = students[1].Id, // Jane Smith
                    CourseOfferingId = offerings[2].Id, // CS301
                    Status = "ENROLLED",
                    Grade = null
                },
                new Enrollment
                {
                    StudentId = students[2].Id, // Bob Johnson
                    CourseOfferingId = offerings[3].Id, // IT101
                    Status = "ENROLLED",
                    Grade = null
                },
                new Enrollment
                {
                    StudentId = students[3].Id, // Alice Williams
                    CourseOfferingId = offerings[3].Id, // IT101
                    Status = "ENROLLED",
                    Grade = null
                }
            };
            context.Enrollments.AddRange(enrollments);
            await context.SaveChangesAsync();

            // Create Classes (New Class Model)
            var classes = new List<Class>
            {
                new Class
                {
                    ClassCode = "CS2024-01",
                    ClassName = "Computer Science Class 2024 - Batch 01",
                    Semester = "Fall",
                    Year = 2024,
                    Program = "Computer Science",
                    InstructorUserId = faculty1.Id,
                    MaxStudents = 30,
                    Status = "OPEN",
                    Description = "Main class for Computer Science students enrolled in Fall 2024"
                },
                new Class
                {
                    ClassCode = "IT2024-01",
                    ClassName = "Information Technology Class 2024 - Batch 01",
                    Semester = "Fall",
                    Year = 2024,
                    Program = "Information Technology",
                    InstructorUserId = faculty2.Id,
                    MaxStudents = 35,
                    Status = "OPEN",
                    Description = "Main class for IT students enrolled in Fall 2024"
                },
                new Class
                {
                    ClassCode = "CS2025-01",
                    ClassName = "Computer Science Class 2025 - Batch 01",
                    Semester = "Spring",
                    Year = 2025,
                    Program = "Computer Science",
                    InstructorUserId = faculty1.Id,
                    MaxStudents = 25,
                    Status = "OPEN",
                    Description = "Main class for Computer Science students enrolled in Spring 2025"
                }
            };
            context.Classes.AddRange(classes);
            await context.SaveChangesAsync();

            // Assign Courses to Classes (ClassCourse)
            var classCourses = new List<ClassCourse>
            {
                // CS2024-01 has CS101, CS201, CS301
                new ClassCourse
                {
                    ClassId = classes[0].Id,
                    CourseId = courses[0].Id, // CS101
                    InstructorUserId = faculty1.Id,
                    Status = "ACTIVE"
                },
                new ClassCourse
                {
                    ClassId = classes[0].Id,
                    CourseId = courses[1].Id, // CS201
                    InstructorUserId = faculty1.Id,
                    Status = "ACTIVE"
                },
                new ClassCourse
                {
                    ClassId = classes[0].Id,
                    CourseId = courses[2].Id, // CS301
                    InstructorUserId = faculty2.Id,
                    Status = "ACTIVE"
                },
                // IT2024-01 has IT101
                new ClassCourse
                {
                    ClassId = classes[1].Id,
                    CourseId = courses[3].Id, // IT101
                    InstructorUserId = faculty2.Id,
                    Status = "ACTIVE"
                },
                // CS2025-01 has CS401
                new ClassCourse
                {
                    ClassId = classes[2].Id,
                    CourseId = courses[4].Id, // CS401
                    InstructorUserId = faculty1.Id,
                    Status = "ACTIVE"
                }
            };
            context.ClassCourses.AddRange(classCourses);
            await context.SaveChangesAsync();

            // Enroll Students to Classes (ClassEnrollment)
            var classEnrollments = new List<ClassEnrollment>
            {
                // CS2024-01 enrollments
                new ClassEnrollment
                {
                    ClassId = classes[0].Id,
                    StudentId = students[0].Id, // John Doe
                    Status = "ENROLLED",
                    EnrollmentDate = DateTime.Now
                },
                new ClassEnrollment
                {
                    ClassId = classes[0].Id,
                    StudentId = students[1].Id, // Jane Smith
                    Status = "ENROLLED",
                    EnrollmentDate = DateTime.Now
                },
                new ClassEnrollment
                {
                    ClassId = classes[0].Id,
                    StudentId = students[4].Id, // Charlie Brown
                    Status = "ENROLLED",
                    EnrollmentDate = DateTime.Now
                },
                // IT2024-01 enrollments
                new ClassEnrollment
                {
                    ClassId = classes[1].Id,
                    StudentId = students[2].Id, // Bob Johnson
                    Status = "ENROLLED",
                    EnrollmentDate = DateTime.Now
                },
                new ClassEnrollment
                {
                    ClassId = classes[1].Id,
                    StudentId = students[3].Id, // Alice Williams
                    Status = "ENROLLED",
                    EnrollmentDate = DateTime.Now
                }
            };
            context.ClassEnrollments.AddRange(classEnrollments);
            await context.SaveChangesAsync();
        }

        public static async Task SeedClassesAsync(ApplicationDbContext context)
        {
            // Check if classes already exist
            if (context.Classes.Any())
            {
                return; // Classes already seeded
            }

            // Get Faculty Users
            var faculty1 = await context.Users.FirstOrDefaultAsync(u => u.Username == "faculty1");
            var faculty2 = await context.Users.FirstOrDefaultAsync(u => u.Username == "faculty2");

            if (faculty1 == null || faculty2 == null)
            {
                throw new InvalidOperationException("Faculty users not found. Please ensure faculty1 and faculty2 exist.");
            }

            // Get Courses
            var courses = await context.Courses.ToListAsync();
            if (courses.Count < 5)
            {
                throw new InvalidOperationException("Not enough courses found. Please ensure at least 5 courses exist.");
            }

            var cs101 = courses.FirstOrDefault(c => c.CourseCode == "CS101");
            var cs201 = courses.FirstOrDefault(c => c.CourseCode == "CS201");
            var cs301 = courses.FirstOrDefault(c => c.CourseCode == "CS301");
            var it101 = courses.FirstOrDefault(c => c.CourseCode == "IT101");
            var cs401 = courses.FirstOrDefault(c => c.CourseCode == "CS401");

            if (cs101 == null || cs201 == null || cs301 == null || it101 == null || cs401 == null)
            {
                throw new InvalidOperationException("Required courses not found. Please ensure CS101, CS201, CS301, IT101, and CS401 exist.");
            }

            // Get Students
            var students = await context.Students.ToListAsync();
            if (students.Count < 5)
            {
                throw new InvalidOperationException("Not enough students found. Please ensure at least 5 students exist.");
            }

            var johnDoe = students.FirstOrDefault(s => s.StudentCode == "BD00001");
            var janeSmith = students.FirstOrDefault(s => s.StudentCode == "BD00002");
            var bobJohnson = students.FirstOrDefault(s => s.StudentCode == "BD00003");
            var aliceWilliams = students.FirstOrDefault(s => s.StudentCode == "BD00004");
            var charlieBrown = students.FirstOrDefault(s => s.StudentCode == "BD00005");

            if (johnDoe == null || janeSmith == null || bobJohnson == null || aliceWilliams == null || charlieBrown == null)
            {
                throw new InvalidOperationException("Required students not found. Please ensure BD00001, BD00002, BD00003, BD00004, and BD00005 exist.");
            }

            // Create Classes
            var classes = new List<Class>
            {
                new Class
                {
                    ClassCode = "CS2024-01",
                    ClassName = "Computer Science Class 2024 - Batch 01",
                    Semester = "Fall",
                    Year = 2024,
                    Program = "Computer Science",
                    InstructorUserId = faculty1.Id,
                    MaxStudents = 30,
                    Status = "OPEN",
                    Description = "Main class for Computer Science students enrolled in Fall 2024"
                },
                new Class
                {
                    ClassCode = "IT2024-01",
                    ClassName = "Information Technology Class 2024 - Batch 01",
                    Semester = "Fall",
                    Year = 2024,
                    Program = "Information Technology",
                    InstructorUserId = faculty2.Id,
                    MaxStudents = 35,
                    Status = "OPEN",
                    Description = "Main class for IT students enrolled in Fall 2024"
                },
                new Class
                {
                    ClassCode = "CS2025-01",
                    ClassName = "Computer Science Class 2025 - Batch 01",
                    Semester = "Spring",
                    Year = 2025,
                    Program = "Computer Science",
                    InstructorUserId = faculty1.Id,
                    MaxStudents = 25,
                    Status = "OPEN",
                    Description = "Main class for Computer Science students enrolled in Spring 2025"
                }
            };
            context.Classes.AddRange(classes);
            await context.SaveChangesAsync();

            // Assign Courses to Classes (ClassCourse)
            var classCourses = new List<ClassCourse>
            {
                // CS2024-01 has CS101, CS201, CS301
                new ClassCourse
                {
                    ClassId = classes[0].Id,
                    CourseId = cs101.Id,
                    InstructorUserId = faculty1.Id,
                    Status = "ACTIVE"
                },
                new ClassCourse
                {
                    ClassId = classes[0].Id,
                    CourseId = cs201.Id,
                    InstructorUserId = faculty1.Id,
                    Status = "ACTIVE"
                },
                new ClassCourse
                {
                    ClassId = classes[0].Id,
                    CourseId = cs301.Id,
                    InstructorUserId = faculty2.Id,
                    Status = "ACTIVE"
                },
                // IT2024-01 has IT101
                new ClassCourse
                {
                    ClassId = classes[1].Id,
                    CourseId = it101.Id,
                    InstructorUserId = faculty2.Id,
                    Status = "ACTIVE"
                },
                // CS2025-01 has CS401
                new ClassCourse
                {
                    ClassId = classes[2].Id,
                    CourseId = cs401.Id,
                    InstructorUserId = faculty1.Id,
                    Status = "ACTIVE"
                }
            };
            context.ClassCourses.AddRange(classCourses);
            await context.SaveChangesAsync();

            // Enroll Students to Classes (ClassEnrollment)
            var classEnrollments = new List<ClassEnrollment>
            {
                // CS2024-01 enrollments
                new ClassEnrollment
                {
                    ClassId = classes[0].Id,
                    StudentId = johnDoe.Id,
                    Status = "ENROLLED",
                    EnrollmentDate = DateTime.Now
                },
                new ClassEnrollment
                {
                    ClassId = classes[0].Id,
                    StudentId = janeSmith.Id,
                    Status = "ENROLLED",
                    EnrollmentDate = DateTime.Now
                },
                new ClassEnrollment
                {
                    ClassId = classes[0].Id,
                    StudentId = charlieBrown.Id,
                    Status = "ENROLLED",
                    EnrollmentDate = DateTime.Now
                },
                // IT2024-01 enrollments
                new ClassEnrollment
                {
                    ClassId = classes[1].Id,
                    StudentId = bobJohnson.Id,
                    Status = "ENROLLED",
                    EnrollmentDate = DateTime.Now
                },
                new ClassEnrollment
                {
                    ClassId = classes[1].Id,
                    StudentId = aliceWilliams.Id,
                    Status = "ENROLLED",
                    EnrollmentDate = DateTime.Now
                }
            };
            context.ClassEnrollments.AddRange(classEnrollments);
            await context.SaveChangesAsync();
        }
    }
}

