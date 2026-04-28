using System.ComponentModel.DataAnnotations;

namespace projectwdt.Models
{
    public class Enrollment
    {
        [Key]
        public int EnrollmentId { get; set; }

        public DateTime EnrolledAt { get; set; } = DateTime.Now;

        public bool IsPaid { get; set; } // هل تم الدفع؟

        public int UserId { get; set; }
        public Users? User { get; set; }

        public int CourseId { get; set; }
        public Course? Course { get; set; }
    }
}
