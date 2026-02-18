using Microsoft.EntityFrameworkCore;
using SocialMedia.Domain.Entities;
using SocialMedia.Domain.Interfaces;
using SocialMedia.Infrastructure.Persistence;

namespace SocialMedia.Infrastructure.Repositories;

public class UserRepository : IUserRepository
{
    private readonly SocialMediaDbContext _context;

    public UserRepository(SocialMediaDbContext context)
    {
        _context = context;
    }

    public async Task<User?> GetByIdAsync(long userId)
    {
        return await _context.Users.FindAsync(userId);
    }

    public async Task<User> CreateUserAsync(User user)
    {
        _context.Users.Add(user);
        await _context.SaveChangesAsync();
        return user;
    }
}
