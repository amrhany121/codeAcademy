using System.ComponentModel.DataAnnotations;

namespace projectwdt.Models
{
    public class Users
    {
        [Key]
        public int UserId { get; set; }

        [Required(ErrorMessage = "الاسم مطلوب")]
        public string Name { get; set; }

        [Required(ErrorMessage = "الايميل مطلوب")]
        [EmailAddress(ErrorMessage = "صيغة الايميل غير صحيحة")]
        public string Email { get; set; }

        [Required(ErrorMessage = "كلمة المرور مطلوبة"), MinLength(8, ErrorMessage = "كلمة السر يجب ان تكون 8 حروف على الأقل")]
        [DataType(DataType.Password)]
        public string Password { get; set; }

        public string? Role { get; set; } // "Admin", "Instructor", "Student"

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // العلاقات (Navigations)
        public ICollection<Course>? TaughtCourses { get; set; } // للمدرسين
        public ICollection<Enrollment>? Enrollments { get; set; } // للطلبة
        public ICollection<Review>? Reviews { get; set; }
        // ========== العلاقات الجديدة ==========
       
        public virtual ICollection<LessonProgress> LessonProgresses { get; set; } = new List<LessonProgress>();
        public virtual ICollection<Wishlist> Wishlists { get; set; } = new List<Wishlist>();
    }
}
