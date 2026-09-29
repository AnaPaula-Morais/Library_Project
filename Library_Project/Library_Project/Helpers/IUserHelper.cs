using Library_Project.Data.Entities;
using Microsoft.AspNetCore.Identity;

namespace Library_Project.Helpers
{
    public interface IUserHelper
    {
        Task<User> GetUserByEmailAsync(string email);

        Task<IdentityResult> AddUserAsync(User user, string password);
    }
}
