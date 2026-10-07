using Library_Project.Data.Entities;
using Library_Project.Models;
using Microsoft.AspNetCore.Identity;

namespace Library_Project.Helpers
{
    public interface IUserHelper
    {
        Task<User> GetUserByEmailAsync(string email);

        Task<IdentityResult> AddUserAsync(User user, string password);

        Task<SignInResult> LoginAsync(LoginViewModel model);

        Task LogoutAsync();
    }
}
