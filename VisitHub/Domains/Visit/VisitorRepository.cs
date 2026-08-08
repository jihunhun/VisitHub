using VisitHub.Infrastructure.Data;
using VisitHub.Infrastructure.Data.BaseRepositoris;
using VisitHub.Infrastructure.Data.Entities;

namespace VisitHub.Domains.Visit;

public class VisitorRepository : BaseRepository<Visitor>, IVisitorRepository
{
    public VisitorRepository(AppDbContext db) : base(db) { }
}