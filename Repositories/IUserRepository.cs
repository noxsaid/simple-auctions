using SimpleAuctions.Models;
using SimpleAuctions.Repositories;

namespace SimpleAuctions.Repositories;

public interface IUserRepository
{
    Task<User?> GetByEmail(string email);
    Task<User?> GetById(int id);
    Task<User> Create(string email, string passwordHash);
}