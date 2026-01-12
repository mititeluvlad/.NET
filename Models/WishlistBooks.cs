using System.ComponentModel.DataAnnotations.Schema;

namespace BookZone.Models
{
    public class WishlistBooks
    {
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public int? WishlistId { get; set; }
        public int? BookId { get; set; }
        public virtual Book? Book { get; set; }

        public virtual Wishlist? Wishlist { get; set; }
    }
}
