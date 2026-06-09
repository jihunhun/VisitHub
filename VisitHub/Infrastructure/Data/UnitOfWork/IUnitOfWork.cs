using VisitHub.Domains.Grades;
using VisitHub.Domains.Users;

namespace VisitHub.Infrastructure.Data.UnitOfWork;

public interface IUnitOfWork : IDisposable
{
    IUserRepository Users { get; }
    IGradeRepository Grades { get; }
    
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}