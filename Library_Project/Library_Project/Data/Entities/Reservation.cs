using System.ComponentModel.DataAnnotations;

namespace Library_Project.Data.Entities
{
    public class Reservation
    {
        public int Id { get; set; }

        public Reader Reader { get; set; }

        public int ReaderId { get; set; }
        public Book Book { get; set; }

        public int BookId { get; set; }

        public bool isReturned { get; set; }

        [Display(Name = "Reservation Date")]
        public DateTime ReservationDate { get; set; }
    }
}
