using Microsoft.EntityFrameworkCore.Storage;
using VisitHub.Domains.ApprovalLines;
using VisitHub.Domains.Email;
using VisitHub.Domains.Grades;
using VisitHub.Domains.Users;
using VisitHub.Domains.Visit;
using VisitHub.Infrastructure.Data.UnitOfWork;

namespace VisitHub.Tests.TestSupport;

/// <summary>SaveChangesAsync만 지정한 예외를 던지고 나머지는 inner에 위임</summary>
public sealed class FailingSaveUnitOfWork(IUnitOfWork inner, Exception toThrow) : IUnitOfWork
{
    public IUserRepository Users => inner.Users;
    public IGradeRepository Grades => inner.Grades;
    public IEmailRepository Emails => inner.Emails;
    public IEmailOutboxRepository EmailOutboxes => inner.EmailOutboxes;
    public IUserSessionRepository UserSessions => inner.UserSessions;
    public IApprovalLineRespository ApprovalLines => inner.ApprovalLines;
    public IVisitorRepository Visitors => inner.Visitors;
    public IVisitReserveRepository VisitReserve => inner.VisitReserve;
    public IVisitorTypeRepository VisitorTypes => inner.VisitorTypes;
    public IVisitReserveVisitorRepository VisitReserveVisitors => inner.VisitReserveVisitors;
    public IVisitApprovalRepository VisitApprovals => inner.VisitApprovals;

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => throw toThrow;

    public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
        => inner.BeginTransactionAsync(cancellationToken);

    public void Dispose() => inner.Dispose();
}
