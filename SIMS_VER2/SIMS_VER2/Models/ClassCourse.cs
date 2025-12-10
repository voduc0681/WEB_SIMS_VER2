using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SIMS_VER2.Models
{
    public class ClassCourse
    {
        public int Id { get; set; }
        
        [Required]
        [Display(Name = "Class")]
        public int ClassId { get; set; }
        public Class Class { get; set; } = null!;
        
        [Required]
        [Display(Name = "Course")]
        public int CourseId { get; set; }
        public Course Course { get; set; } = null!;
        
        [Display(Name = "Instructor")]
        public int? InstructorUserId { get; set; }
        
        [ForeignKey("InstructorUserId")]
        public User? Instructor { get; set; }
        
        [StringLength(20)]
        [Display(Name = "Status")]
        public string Status { get; set; } = "ACTIVE";
        
        // Unique constraint: a course can only be assigned once to a class
        // Handled in DbContext
    }
}

