using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SIMS_VER2.Models
{
    public class CourseOffering
    {
        public int Id { get; set; }
        
        [Required(ErrorMessage = "Please select a course")]
        [Display(Name = "Course")]
        public int CourseId { get; set; }
        public Course Course { get; set; } = null!;
        
        [Required(ErrorMessage = "Semester is required")]
        [StringLength(20)]
        [Display(Name = "Semester")]
        public string Semester { get; set; } = string.Empty;
        
        [Required(ErrorMessage = "Year is required")]
        [Range(2020, 2100, ErrorMessage = "Year must be between 2020 and 2100")]
        [Display(Name = "Year")]
        public int Year { get; set; }
        
        [Required(ErrorMessage = "Class Code is required")]
        [StringLength(20)]
        [Display(Name = "Class Code")]
        public string ClassCode { get; set; } = string.Empty;
        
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
        
        public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
    }
}

