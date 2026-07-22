using VisitHub.Infrastructure.Data;
using VisitHub.Infrastructure.Data.BaseRepositoris;
using VisitHub.Infrastructure.Data.Entities;

namespace VisitHub.Domains.Email;

public class EmailOutboxRepository : BaseRepository<EmailOutbox>, IEmailOutboxRepository
{
    public EmailOutboxRepository(AppDbContext db) : base(db) { }
}