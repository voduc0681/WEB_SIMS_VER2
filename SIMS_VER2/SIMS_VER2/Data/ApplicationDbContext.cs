using Microsoft.EntityFrameworkCore;
using SIMS_VER2.Models;

namespace SIMS_VER2.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Student> Students { get; set; }
        public DbSet<Course> Courses { get; set; }
        public DbSet<CourseOffering> CourseOfferings { get; set; }
        public DbSet<Enrollment> Enrollments { get; set; }
        public DbSet<Class> Classes { get; set; }
        public DbSet<ClassCourse> ClassCourses { get; set; }
        public DbSet<ClassEnrollment> ClassEnrollments { get; set; }
        public DbSet<CourseGrade> CourseGrades { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // User configuration
            modelBuilder.Entity<User>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => e.Username).IsUnique();
                entity.Property(e => e.Username).IsRequired().HasMaxLength(50);
                entity.Property(e => e.PasswordHash).IsRequired().HasMaxLength(255);
                entity.Property(e => e.Role).IsRequired();
                entity.Property(e => e.Active).HasDefaultValue(true);
            });

            // Student configuration
            modelBuilder.Entity<Student>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => e.StudentCode).IsUnique();
                entity.Property(e => e.StudentCode).IsRequired().HasMaxLength(10);
                entity.Property(e => e.FullName).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Gender).HasMaxLength(10);
                entity.Property(e => e.Email).HasMaxLength(100);
                entity.Property(e => e.Phone).HasMaxLength(20);
                entity.Property(e => e.Address).HasMaxLength(200);
                entity.Property(e => e.Program).HasMaxLength(50);
                entity.Property(e => e.Intake).HasMaxLength(20);
                entity.Property(e => e.Status).HasMaxLength(20).HasDefaultValue("ACTIVE");
                entity.HasOne(e => e.User)
                    .WithOne()
                    .HasForeignKey<Student>(e => e.UserId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            // Course configuration
            modelBuilder.Entity<Course>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => e.CourseCode).IsUnique();
                entity.Property(e => e.CourseCode).IsRequired().HasMaxLength(20);
                entity.Property(e => e.CourseName).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Description).HasMaxLength(500);
                entity.Property(e => e.Credits).IsRequired();
                entity.Property(e => e.Program).HasMaxLength(50);
                entity.Property(e => e.Type).HasMaxLength(20);
            });

            // CourseOffering configuration
            modelBuilder.Entity<CourseOffering>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Semester).IsRequired().HasMaxLength(20);
                entity.Property(e => e.ClassCode).IsRequired().HasMaxLength(20);
                entity.Property(e => e.MaxStudents).IsRequired();
                entity.Property(e => e.Status).HasMaxLength(20).HasDefaultValue("OPEN");
                entity.HasOne(e => e.Course)
                    .WithMany(c => c.CourseOfferings)
                    .HasForeignKey(e => e.CourseId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Instructor)
                    .WithMany()
                    .HasForeignKey(e => e.InstructorUserId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            // Enrollment configuration
            modelBuilder.Entity<Enrollment>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Status).HasMaxLength(20).HasDefaultValue("ENROLLED");
                entity.Property(e => e.Grade).HasColumnType("decimal(5,2)");
                entity.HasOne(e => e.Student)
                    .WithMany(s => s.Enrollments)
                    .HasForeignKey(e => e.StudentId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.CourseOffering)
                    .WithMany(co => co.Enrollments)
                    .HasForeignKey(e => e.CourseOfferingId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasIndex(e => new { e.StudentId, e.CourseOfferingId }).IsUnique();
            });

            // Class configuration
            modelBuilder.Entity<Class>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => new { e.ClassCode, e.Semester, e.Year }).IsUnique();
                entity.Property(e => e.ClassCode).IsRequired().HasMaxLength(20);
                entity.Property(e => e.ClassName).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Semester).IsRequired().HasMaxLength(20);
                entity.Property(e => e.Program).HasMaxLength(50);
                entity.Property(e => e.Status).HasMaxLength(20).HasDefaultValue("OPEN");
                entity.Property(e => e.Description).HasMaxLength(500);
                entity.HasOne(e => e.Instructor)
                    .WithMany()
                    .HasForeignKey(e => e.InstructorUserId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            // ClassCourse configuration (many-to-many between Class and Course)
            modelBuilder.Entity<ClassCourse>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => new { e.ClassId, e.CourseId }).IsUnique();
                entity.Property(e => e.Status).HasMaxLength(20).HasDefaultValue("ACTIVE");
                entity.HasOne(e => e.Class)
                    .WithMany(c => c.ClassCourses)
                    .HasForeignKey(e => e.ClassId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.Course)
                    .WithMany(c => c.ClassCourses)
                    .HasForeignKey(e => e.CourseId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Instructor)
                    .WithMany()
                    .HasForeignKey(e => e.InstructorUserId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            // ClassEnrollment configuration
            modelBuilder.Entity<ClassEnrollment>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => new { e.StudentId, e.ClassId }).IsUnique();
                entity.Property(e => e.Status).HasMaxLength(20).HasDefaultValue("ENROLLED");
                entity.Property(e => e.EnrollmentDate).HasDefaultValueSql("GETDATE()");
                entity.HasOne(e => e.Student)
                    .WithMany()
                    .HasForeignKey(e => e.StudentId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.Class)
                    .WithMany(c => c.ClassEnrollments)
                    .HasForeignKey(e => e.ClassId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // CourseGrade configuration
            modelBuilder.Entity<CourseGrade>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => new { e.ClassEnrollmentId, e.CourseId }).IsUnique();
                entity.Property(e => e.Grade).HasColumnType("decimal(5,2)");
                entity.Property(e => e.Notes).HasMaxLength(500);
                entity.HasOne(e => e.ClassEnrollment)
                    .WithMany(ce => ce.CourseGrades)
                    .HasForeignKey(e => e.ClassEnrollmentId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.Course)
                    .WithMany()
                    .HasForeignKey(e => e.CourseId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}

