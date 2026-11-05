using System.ComponentModel.DataAnnotations;

namespace Library_Project.Models
{
    public class RecoverPasswordViewModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; }
    }
}
