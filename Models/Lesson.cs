using System.ComponentModel.DataAnnotations;

namespace projectwdt.Models
{
    public class Lesson
    {
        public int LessonId { get; set; }

        [Required(ErrorMessage = "عنوان الدرس مطلوب")]
        public string Title { get; set; }

        [Url(ErrorMessage = "الرجاء إدخال رابط صحيح")]
        public string? VideoUrl { get; set; }

        public int Order { get; set; }

        // ✅ تعديل: المدة كـ string من غير Regex عشان تقدر تدخل أي صيغة
        public string? Duration { get; set; }

        public string? Description { get; set; }

        public int CourseId { get; set; }
        public Course? Course { get; set; }

        // ✅ إضافة خاصية CreatedAt (تاريخ الإضافة)
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // ========== العلاقات الجديدة ==========
        public virtual ICollection<LessonProgress> LessonProgresses { get; set; } = new List<LessonProgress>();
        
    }
}