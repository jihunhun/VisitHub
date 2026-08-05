using VisitHub.Infrastructure.Data;
using VisitHub.Infrastructure.Data.BaseRepositoris;
using VisitHub.Infrastructure.Data.Entities;

namespace VisitHub.Domains.ApprovalLines;

public class ApprovalLineRepository : BaseRepository<ApprovalLine>, IApprovalLineRespository
{
    public ApprovalLineRepository(AppDbContext db) : base(db) { }
}