using System.ComponentModel.DataAnnotations;

namespace Library_Project.Models
{
    public class ChangeUserViewModel
    {
        [Required]
        [Display(Name = "First Name")]
        public string FirstName { get; set; }

        [Required]
        [Display(Name = "Last Name")]
        public string LastName { get; set; }

        [Display(Name = "Current Image")]
        public string ImageUrl { get; set; }

        [Display(Name = "New Image")]
        public IFormFile ImageFile { get; set; }

        public string ImageFullPath => string.IsNullOrEmpty(ImageUrl)
           ? "/images/user/noImage.png"
           : (ImageUrl.StartsWith("http") ? ImageUrl : $"/{ImageUrl.TrimStart('~', '/').Replace('\\', '/')}");

    }
}
