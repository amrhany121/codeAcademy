using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace projectwdt.Models
{
    public class Wishlist
    {
        [Key]
        public int WishlistId { get; set; }

        [Required]
        public int UserId { get; set; }

        [Required]
        public int CourseId { get; set; }

        // تاريخ الإضافة للمفضلة
        public DateTime AddedAt { get; set; } = DateTime.Now;

        // العلاقات
        [ForeignKey("UserId")]
        public virtual Users User { get; set; }

        [ForeignKey("CourseId")]
        public virtual Course Course { get; set; }
    }
}