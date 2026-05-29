using Microsoft.EntityFrameworkCore;
using VisitHub.Domains.Users;

namespace VisitHub.Infrastructure.Data.UnitOfWork;

public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _db;
    
    private IUserRepository? _userRepository;

    public UnitOfWork(IDbContextFactory<AppDbContext> factory)
    {
        _db = factory.CreateDbContext();
    }
    
    public void Dispose() => _db.Dispose();
    
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => _db.SaveChangesAsync(cancellationToken);

    public IUserRepository Users
        => _userRepository ??= new UserRepository(_db);
}