using System.ComponentModel.DataAnnotations;

namespace BookZone.Models
{
    public class Category
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Category Name is required")]
        [MaxLength(50, ErrorMessage = "Category name cant't have more than 50 characters")]
        
        public string Name { get; set; }

        public virtual ICollection<Book>? Books { get; set; } = null;
    }
}
