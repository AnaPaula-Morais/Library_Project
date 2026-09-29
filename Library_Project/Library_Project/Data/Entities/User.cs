using Microsoft.AspNetCore.Identity;

namespace Library_Project.Data.Entities
{
    public class User: IdentityUser
    {
        public string FirstName { get; set; }

        public string LastName { get; set; }


    }
}
