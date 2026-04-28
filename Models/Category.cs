using System.ComponentModel.DataAnnotations;

namespace projectwdt.Models
{
    public class Category
    {
        [Key]
        public int CategoryId { get; set; }


        
        [Required(ErrorMessage = "اسم القسم مطلوب")]
        [Display(Name = "اسم القسم")]
        public string CategoryName { get; set; }

        public ICollection<Course>? Courses { get; set; }
    }
}
