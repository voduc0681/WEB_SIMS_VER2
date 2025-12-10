using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SIMS_VER2.Models
{
    public class Class
    {
        public int Id { get; set; }
        
        [Required(ErrorMessage = "Class Code is required")]
        [StringLength(20)]
        [Display(Name = "Class Code")]
        public string ClassCode { get; set; } = string.Empty;
        
        [Required(ErrorMessage = "Class Name is required")]
        [StringLength(100)]
        [Display(Name = "Class Name")]
        public string ClassName { get; set; } = string.Empty;
        
        [Required(ErrorMessage = "Semester is required")]
        [StringLength(20)]
        [Display(Name = "Semester")]
        public string Semester { get; set; } = string.Empty;
        
        [Required(ErrorMessage = "Year is required")]
        [Range(2020, 2100, ErrorMessage = "Year must be between 2020 and 2100")]
        [Display(Name = "Year")]
        public int Year { get; set; }
        
        [StringLength(50)]
        [Display(Name = "Program")]
        public string? Program { get; set; }
        
        [Display(Name = "Instructor")]
        public int? InstructorUserId { get; set; }
        
        [ForeignKey("InstructorUserId")]
        public User? Instructor { get; set; }
        
        [Required(ErrorMessage = "Max Students is required")]
        [Range(1, 1000, ErrorMessage = "Max Students must be between 1 and 1000")]
        [Display(Name = "Max Students")]
        public int MaxStudents { get; set; }
        
        [StringLength(20)]
        [Display(Name = "Status")]
        public string Status { get; set; } = "OPEN";
        
        [StringLength(500)]
        [Display(Name = "Description")]
        public string? Description { get; set; }
        
        // Navigation properties
        public ICollection<ClassCourse> ClassCourses { get; set; } = new List<ClassCourse>();
        public ICollection<ClassEnrollment> ClassEnrollments { get; set; } = new List<ClassEnrollment>();
    }
}

