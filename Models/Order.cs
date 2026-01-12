using System.ComponentModel.DataAnnotations;

namespace BookZone.Models
{
    public class Order
    {
        [Key]
        public int Id { get; set; }

        public DateTime Date { get; set; }

        [Required(ErrorMessage = "Address is required")]
        [MaxLength(200, ErrorMessage = "Address can't have more than 200 characters")]
        public string Address { get; set; }

        public float TotalAmount { get; set; } = 0;

        public bool Status { get; set; } = false;

        public virtual ICollection<OrderBooks>? OrderBooks { get; set; }
        public string? UserId { get; set; }

        public virtual ApplicationUser? User { get; set; }

    }
}
