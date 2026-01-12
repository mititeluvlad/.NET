using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations.Schema;

namespace BookZone.Models
{
    public class ApplicationUser : IdentityUser
    {
        public virtual ICollection<Book>? Books { get; set; }

        public virtual ICollection<Order>? Orders { get; set; }

        public virtual ICollection<Review>? Reviews { get; set; }   
        
        public string? FirstName { get; set; }  

        public string? LastName { get; set; }

        [NotMapped]
        public IEnumerable<SelectListItem>? AllRoles { get; set; }

        public virtual Wishlist? Wishlist { get; set; }

    }
}
