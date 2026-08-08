using VisitHub.Infrastructure.Data;
using VisitHub.Infrastructure.Data.BaseRepositoris;
using VisitHub.Infrastructure.Data.Entities;

namespace VisitHub.Domains.Visit;

public class VisitReserveVisitorRepository : BaseRepository<VisitReserveVisitor>, IVisitReserveVisitorRepository
{
    public VisitReserveVisitorRepository(AppDbContext db) : base(db) { }
}
