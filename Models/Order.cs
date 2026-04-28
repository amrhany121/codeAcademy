using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace projectwdt.Models
{
    public class Order
    {
        [Key]
        public int OrderId { get; set; }

        // ربط بالأدمن أو الطالب اللي بيشتري
        public int UserId { get; set; }
        [ForeignKey("UserId")]
        public Users? User { get; set; }

        // ربط بالكورس اللي هيشتريه
        public int CourseId { get; set; }
        [ForeignKey("CourseId")]
        public Course? Course { get; set; }

        [Required]
        public decimal Amount { get; set; } // السعر اللي اندفع فعلياً

        public DateTime OrderDate { get; set; } = DateTime.Now;

        // حالة الطلب: Pending (انتظار), Completed (تم), Failed (فشل)
        public string Status { get; set; } = "Pending";

        // معرف العملية من بوابة الدفع (عشان تعرف تراجع وراهم)
        public string? PaymentTransactionId { get; set; }
    }
}