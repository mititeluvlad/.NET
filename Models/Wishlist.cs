using System.ComponentModel.DataAnnotations;

namespace BookZone.Models
{
    public class Wishlist
    {
        [Key]
        public int Id { get; set; }

        public virtual ICollection<WishlistBooks> WishlistBooks { get; set; } = new List<WishlistBooks>();
        public string? UserId { get; set; }

        public virtual ApplicationUser? User { get; set; }

        public DateTime? Date { get; set; } = DateTime.Now;
    }
}
