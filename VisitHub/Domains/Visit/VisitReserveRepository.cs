using VisitHub.Infrastructure.Data;
using VisitHub.Infrastructure.Data.BaseRepositoris;
using VisitHub.Infrastructure.Data.Entities;

namespace VisitHub.Domains.Visit;

public class VisitReserveRepository : BaseRepository<VisitReserve>, IVisitReserveRepository
{
    public VisitReserveRepository(AppDbContext db) : base(db) { }
}