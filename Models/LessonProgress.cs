using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace projectwdt.Models
{
    public class LessonProgress
    {
        [Key]
        public int ProgressId { get; set; }

        [Required]
        public int UserId { get; set; }

        [Required]
        public int LessonId { get; set; }

        // نسبة التقدم (0-100)
        [Range(0, 100)]
        public int ProgressPercentage { get; set; } = 0;

        // هل اكتمل الدرس؟
        public bool IsCompleted { get; set; } = false;

        // آخر وقت شاهد فيه الطالب
        public DateTime LastWatchedAt { get; set; } = DateTime.Now;

        // وقت إكمال الدرس (إن اكتمل)
        public DateTime? CompletedAt { get; set; }

        // العلاقات
        [ForeignKey("UserId")]
        public virtual Users User { get; set; }

        [ForeignKey("LessonId")]
        public virtual Lesson Lesson { get; set; }
    }
}