using System.ComponentModel.DataAnnotations;

namespace BookZone.Models
{
    public class Publisher
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Publisher Name is required")]

        [MaxLength(50, ErrorMessage = "Publisher name cant't have more than 50 characters")]
        public string Name { get; set; }

        public string? Country { get; set; }

        [Required(ErrorMessage = "Publisher email is required")]
        [MaxLength(100, ErrorMessage = "Publisher email cant't have more than 50 characters")]
        [EmailAddress(ErrorMessage = "Invalid Email Address")]
        public string Email { get; set; }   

        public virtual ICollection<Book>? Books { get; set; }
    }
}
