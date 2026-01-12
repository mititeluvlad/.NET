using System.ComponentModel.DataAnnotations;

namespace BookZone.Models
{
    public class Review
    {
        [Key]
        public int Id { get; set; }

        public string? UserId { get; set; }

        [Required(ErrorMessage = "Content is required")]
        [MaxLength(1000, ErrorMessage = "Content can't have more than 1000 characters")]
        public string Content { get; set; }

        public DateTime Date { get; set; }

        public virtual ApplicationUser? User { get; set; }

        public int BookId { get; set; }

        public virtual Book? Book { get; set; }

        [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5")]
        public int? Rating { get; set; } 
    }
}
