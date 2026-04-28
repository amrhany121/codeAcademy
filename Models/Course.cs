using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace projectwdt.Models
{
    public class Course
    {
        [Key]
        public int CourseId { get; set; }

        [Required(ErrorMessage = "عنوان الكورس مطلوب")]
        public string Title { get; set; }

        public string? Description { get; set; }

        [Required(ErrorMessage = "السعر مطلوب")]
        [Range(0, 10000)]
        public decimal Price { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // المدرس
        public int InstructorId { get; set; }
        [ForeignKey("InstructorId")]
        public Users? Instructor { get; set; }

        public string? ImageUrl { get; set; }

        [NotMapped] // عشان ميحاولش يعملها عمود في الداتا بيز
        public IFormFile? ImageFile { get; set; }
        // القسم
        public int CategoryId { get; set; }
        [ForeignKey("CategoryId")]
        public Category? Category { get; set; }

        // العلاقات
        public ICollection<Lesson>? Lessons { get; set; }
        public ICollection<Enrollment>? Enrollments { get; set; }
        public ICollection<Review>? Reviews { get; set; }

        // ========== العلاقات الجديدة ==========
        public virtual ICollection<Wishlist> Wishlists { get; set; } = new List<Wishlist>();
    }
}
