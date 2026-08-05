using VisitHub.Domains.ApprovalLines;
using VisitHub.Domains.Email;
using VisitHub.Domains.Grades;
using VisitHub.Domains.Users;

namespace VisitHub.Infrastructure.Data.UnitOfWork;

public interface IUnitOfWork : IDisposable
{
    IUserRepository Users { get; }
    IGradeRepository Grades { get; }
    IEmailRepository Emails { get; }
    IEmailOutboxRepository EmailOutboxes { get; }
    IUserSessionRepository UserSessions { get; }
    IApprovalLineRespository ApprovalLines { get; }
    
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}