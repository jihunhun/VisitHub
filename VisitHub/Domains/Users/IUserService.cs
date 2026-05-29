using VisitHub.Infrastructure.Data.Entities;

namespace VisitHub.Domains.Users;

public interface IUserService
{
    Task RegisterUserAsync(User user);
}