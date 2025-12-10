using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SIMS_VER2.Models
{
    public class ClassEnrollment
    {
        public int Id { get; set; }
        
        [Required]
        [Display(Name = "Student")]
        public int StudentId { get; set; }
        public Student Student { get; set; } = null!;
        
        [Required]
        [Display(Name = "Class")]
        public int ClassId { get; set; }
        public Class Class { get; set; } = null!;
        
        [StringLength(20)]
        [Display(Name = "Status")]
        public string Status { get; set; } = "ENROLLED";
        
        [DataType(DataType.Date)]
        [Display(Name = "Enrollment Date")]
        public DateTime EnrollmentDate { get; set; } = DateTime.Now;
        
        // Navigation property for grades (one enrollment can have multiple course grades)
        public ICollection<CourseGrade> CourseGrades { get; set; } = new List<CourseGrade>();
    }
}

