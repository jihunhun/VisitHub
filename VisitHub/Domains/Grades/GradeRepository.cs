using VisitHub.Infrastructure.Data;
using VisitHub.Infrastructure.Data.BaseRepositoris;
using VisitHub.Infrastructure.Data.Entities;

namespace VisitHub.Domains.Grades;

public class GradeRepository : BaseRepository<Grade>, IGradeRepository
{
    public GradeRepository(AppDbContext db) : base(db) { }
}