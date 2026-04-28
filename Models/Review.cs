using System.ComponentModel.DataAnnotations;

namespace projectwdt.Models
{
    public class Review
    {
        [Key]
        public int ReviewId { get; set; }

        [Range(1, 5)]
        public int Rating { get; set; }

        public string? Comment { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public int UserId { get; set; }
        public Users? User { get; set; }

        public int CourseId { get; set; }
        public Course? Course { get; set; }
    }
}
