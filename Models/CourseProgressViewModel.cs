using System;

namespace projectwdt.Models
{
    public class CourseProgressViewModel
    {
        public int CourseId { get; set; }
        public string CourseTitle { get; set; }
        public string? CourseImage { get; set; }
        public string? InstructorName { get; set; }
        public int TotalLessons { get; set; }
        public int CompletedLessons { get; set; }
        public int ProgressPercentage { get; set; }
        public bool IsPaid { get; set; }
        public string? LastWatchedLessonTitle { get; set; }
        public DateTime? LastWatchedAt { get; set; }
    }
}