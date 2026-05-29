using Microsoft.EntityFrameworkCore;

namespace VisitHub.Infrastructure.Data.BaseRepositoris;

public class BaseRepository<TEntity> : IBaseRepository<TEntity> where TEntity : class
{
    protected readonly AppDbContext _db;
    protected readonly DbSet<TEntity> _set;
    
    public BaseRepository(AppDbContext db)
    {
        _db = db;
        _set = _db.Set<TEntity>();
    }
    
    public IQueryable<TEntity> Query() => _set.AsQueryable();
    
    public async Task<TEntity?> FindAsync(params object[] keyValues)
        => await _set.FindAsync(keyValues);
    
    public async Task AddAsync(TEntity entity)
        => await _set.AddAsync(entity);
    
    public void Update(TEntity entity)
        => _set.Update(entity);
    
    public void Delete(TEntity entity)
        => _set.Remove(entity);
}