using VisitHub.Infrastructure.Data;
using VisitHub.Infrastructure.Data.BaseRepositoris;
using VisitHub.Infrastructure.Data.Entities;

namespace VisitHub.Domains.Visit;

public class VisitApprovalRepository : BaseRepository<VisitApproval>, IVisitApprovalRepository
{
    public VisitApprovalRepository(AppDbContext db) : base(db) { }
}
