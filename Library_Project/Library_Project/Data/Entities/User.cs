using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace Library_Project.Data.Entities
{
    public class User: IdentityUser
    {
        public string FirstName { get; set; }

        public string LastName { get; set; }

        [Display(Name = "Image")]
        public string ImageUrl { get; set; }

        public bool MustChangePassword { get; set; }

        public string ImageFullPath => string.IsNullOrEmpty(ImageUrl)
           ? "/images/user/noImage.png"
           :(ImageUrl.StartsWith("http") ? ImageUrl : $"/{ImageUrl.TrimStart('~', '/').Replace('\\', '/')}");
    }
}
