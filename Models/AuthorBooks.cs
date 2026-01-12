using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BookZone.Models
{
    public class AuthorBooks
    {
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; } 

        public int? AuthorId { get; set; }

        public int? BookId { get; set; }

        public virtual Author? Author { get; set; }

        public virtual Book? Book { get; set; }

    }
}
