using VisitHub.Infrastructure.Data;
using VisitHub.Infrastructure.Data.BaseRepositoris;
using VisitHub.Infrastructure.Data.Entities;

namespace VisitHub.Domains.Users;

public class UserSessionRepository : BaseRepository<UserSession>, IUserSessionRepository
{
    public UserSessionRepository(AppDbContext db) : base(db) {}
}