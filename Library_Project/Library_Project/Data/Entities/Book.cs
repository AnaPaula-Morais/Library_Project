using System.ComponentModel.DataAnnotations;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Library_Project.Data.Entities
{
    public class Book
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(250, ErrorMessage = "The field {0} can not exceed {1} characters length.")]
        public string? Title { get; set; }

        public string? Author { get; set; }

        public string? Publisher { get; set; }

        [Display(Name = "Year of publication")]
        public int YearOfPublication { get; set; }

        public string? Category { get; set; }

        public double Stock { get; set; }
       
    }
}
