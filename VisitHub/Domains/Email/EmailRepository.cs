using VisitHub.Infrastructure.Data;
using VisitHub.Infrastructure.Data.BaseRepositoris;
using VisitHub.Infrastructure.Data.Entities;

namespace VisitHub.Domains.Email;

public class EmailRepository : BaseRepository<EmailVerification>, IEmailRepository
{
    public EmailRepository(AppDbContext db) : base(db) { }
}