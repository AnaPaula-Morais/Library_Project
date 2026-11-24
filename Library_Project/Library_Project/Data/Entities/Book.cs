using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Library_Project.Data.Entities
{
    public class Book: IEntity
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(250, ErrorMessage = "The field {0} can not exceed {1} characters length.")]
        public string? Title { get; set; }

        [Required]
        [MaxLength(200, ErrorMessage = "The field {0} can not exceed {1} characters length.")]
        public string? Author { get; set; }

        [Required]
        public string? Publisher { get; set; }

        [Display(Name = "Year of publication")]
        public int YearOfPublication { get; set; }

        [Required]
        public Category Category { get; set; }

        public int CategoryId { get; set; }

        [DisplayFormat(DataFormatString = "{0:N2}", ApplyFormatInEditMode = false)]
        public double Stock { get; set; }

        public User User { get; set; }

        [Display(Name = "Image")]
        public string? ImageUrl { get; set; }

        [NotMapped]
        [Display(Name = "Book Cover")]
        public IFormFile? ImageFile { get; set; }

    }
}
