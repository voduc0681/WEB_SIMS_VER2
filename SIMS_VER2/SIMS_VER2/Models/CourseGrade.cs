using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SIMS_VER2.Models
{
    public class CourseGrade
    {
        public int Id { get; set; }
        
        [Required]
        [Display(Name = "Class Enrollment")]
        public int ClassEnrollmentId { get; set; }
        public ClassEnrollment ClassEnrollment { get; set; } = null!;
        
        [Required]
        [Display(Name = "Course")]
        public int CourseId { get; set; }
        public Course Course { get; set; } = null!;
        
        [Column(TypeName = "decimal(5,2)")]
        [Range(0, 10, ErrorMessage = "Grade must be between 0 and 10")]
        [Display(Name = "Grade")]
        public decimal? Grade { get; set; }
        
        [StringLength(500)]
        [Display(Name = "Notes")]
        public string? Notes { get; set; }
        
        [DataType(DataType.Date)]
        [Display(Name = "Grade Date")]
        public DateTime? GradeDate { get; set; }
        
        // Unique constraint: a student can only have one grade for a course in a class
        // Handled in DbContext
    }
}

