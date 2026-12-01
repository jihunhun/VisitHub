using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using VisitHub.Domains.ApprovalLines;
using VisitHub.Domains.Email;
using VisitHub.Domains.Grades;
using VisitHub.Domains.Users;
using VisitHub.Domains.Visit;

namespace VisitHub.Infrastructure.Data.UnitOfWork;

public class UnitOfWork : IUnitOfWork
{
    // 모든 리포지토리가 같은 _db 인스턴스를 공유
    private readonly AppDbContext _db;
    
    private IUserRepository? _userRepository;
    private IGradeRepository? _gradeRepository;
    private IEmailRepository? _emailRepository;
    private IEmailOutboxRepository? _emailOutboxRepository;
    private IUserSessionRepository? _userSessionRepository;
    private IApprovalLineRespository? _approvalLineRespository;
    private IVisitorRepository? _visitorRepository;
    private IVisitReserveRepository? _visitReserveRepository;
    private IVisitorTypeRepository? _visitorTypeRepository;
    private IVisitReserveVisitorRepository? _visitReserveVisitorRepository;
    private IVisitApprovalRepository? _visitApprovalRepository;

    public UnitOfWork(IDbContextFactory<AppDbContext> factory)
    {
        _db = factory.CreateDbContext();
    }
    
    public void Dispose() => _db.Dispose();
    
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => _db.SaveChangesAsync(cancellationToken);

    public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
        => _db.Database.BeginTransactionAsync(cancellationToken);

    public IUserRepository Users
        => _userRepository ??= new UserRepository(_db);

    public IGradeRepository Grades
        => _gradeRepository ??= new GradeRepository(_db);
    
    public IEmailRepository Emails
        => _emailRepository ??= new EmailRepository(_db);
    
    public IEmailOutboxRepository EmailOutboxes
        => _emailOutboxRepository ??= new EmailOutboxRepository(_db);
    
    public IUserSessionRepository UserSessions
        => _userSessionRepository ??= new UserSessionRepository(_db);
    
    public IApprovalLineRespository ApprovalLines
        => _approvalLineRespository ??= new ApprovalLineRepository(_db);
    
    public IVisitorRepository Visitors
        => _visitorRepository ??= new VisitorRepository(_db);
    
    public IVisitReserveRepository VisitReserve
        => _visitReserveRepository ??= new VisitReserveRepository(_db);
    
    public IVisitorTypeRepository VisitorTypes
        => _visitorTypeRepository ??= new VisitorTypeRepository(_db);
    
    public IVisitReserveVisitorRepository VisitReserveVisitors
        => _visitReserveVisitorRepository ??= new VisitReserveVisitorRepository(_db);
    
    public IVisitApprovalRepository VisitApprovals
        => _visitApprovalRepository ??= new VisitApprovalRepository(_db);
}