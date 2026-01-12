using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BookZone.Models
{
    public class OrderBooks
    {
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]   
        public int Id { get; set; }
        public int? OrderId { get; set; }
        public int? BookId { get; set; }
        public virtual Book? Book { get; set; }

        public virtual Order? Order { get; set; }

        [Range(1,int.MaxValue)]
        public int Quantity { get; set; }

    }
}
