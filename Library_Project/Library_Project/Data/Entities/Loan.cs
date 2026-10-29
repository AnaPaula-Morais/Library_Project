using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Library_Project.Data.Entities
{
    public class Loan : IEntity
    {
        public int Id { get; set; }

        [Display(Name = "Loan Date")]
        public DateTime LoanDate { get; set; }

        [Display(Name = "Due Date")]
        public DateTime DueDate { get; set; }

        [Display(Name = "Return Date")]
        public DateTime? ReturnDate { get; set; }

        public Book Book { get; set; }

        public int BookId { get; set; }

        public Reader Reader { get; set; }

        public int ReaderId { get; set; }

        public bool Returned { get; set; }

        [DisplayFormat(DataFormatString = "{0:C2}", ApplyFormatInEditMode = false)]
        public decimal Fee { get; set; }

        public bool FeePaid { get; set; }
    }
}
