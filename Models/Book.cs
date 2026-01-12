using System.ComponentModel.DataAnnotations;

namespace BookZone.Models
{
    public class Book
    {
        [Key]
        public int Id { get; set; }
        [Required(ErrorMessage = "Title is required")]
        public string Title { get; set; }

        [Required(ErrorMessage = "Categoriy is required")]
        public int CategoryId { get; set; }

        public virtual Category? Category { get; set; }
        public string? UserId { get; set; }

        public virtual ApplicationUser? User { get; set; }

        [Required(ErrorMessage = "Image is required")]
        public string Image { get; set; }

        [Required(ErrorMessage = "Stock is required")]
        [Range(0,int.MaxValue)]
        public int Stock { get; set; }

        [Required(ErrorMessage = "Description is required")]
        public string Description { get; set; }

        public int PublisherId { get; set; }
        public virtual Publisher? Publisher { get; set; }

        [Required(ErrorMessage = "Price is required")]
        [Range(1, int.MaxValue)]
        public float Price { get; set; } = 0;

        [Required(ErrorMessage = "Publication Date is required")]
        [DataType(DataType.Date)]
        public DateTime PublishDate { get; set; }

        public virtual ICollection<AuthorBooks>? AuthorBooks { get; set; } = new List<AuthorBooks>();

        public virtual ICollection<Review>? Reviews { get; set; } = new List<Review>();

        public virtual ICollection<OrderBooks>? OrderBooks { get; set; } = new List<OrderBooks>();

        public virtual ICollection<WishlistBooks>? WishlistBooks { get; set; } = new List<WishlistBooks>();

        public bool Approved { get; set; }

        public bool Seen { get; set; } = false;

        public string? Question { get; set; }

        public string? Answer { get; set; }

        public DateTime? AnswerDate { get; set; }   
    }
}
