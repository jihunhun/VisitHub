using VisitHub.Infrastructure.Data;
using VisitHub.Infrastructure.Data.BaseRepositoris;
using VisitHub.Infrastructure.Data.Entities;

namespace VisitHub.Domains.Visit;

public class VisitorTypeRepository : BaseRepository<VisitorType>, IVisitorTypeRepository
{
    public VisitorTypeRepository(AppDbContext db) : base(db) { }
}