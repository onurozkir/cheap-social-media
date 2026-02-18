using System.Threading.Tasks;
using SocialMedia.Domain.Entities;

namespace SocialMedia.Domain.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(long userId);
    Task<User> CreateUserAsync(User user);
}
