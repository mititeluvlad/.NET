using System.ComponentModel.DataAnnotations;

namespace BookZone.Models
{
    public class Author
    {
        [Key]
        public int Id { get; set; }
        [Required(ErrorMessage = "Author first name is required")]
        public string FirstName { get; set; }
        [Required(ErrorMessage = "Author last name is required")]
        public string LastName { get; set; }

        [Required(ErrorMessage = "Publisher email is required")]
        [MaxLength(100, ErrorMessage = "Publisher email cant't have more than 50 characters")]
        [EmailAddress(ErrorMessage = "Invalid Email Address")]
        public string Email { get; set; }

        public virtual ICollection<AuthorBooks>? AuthorBooks { get; set; }
    }
}
