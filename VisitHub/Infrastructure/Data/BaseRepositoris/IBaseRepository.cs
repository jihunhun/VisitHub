namespace VisitHub.Infrastructure.Data.BaseRepositoris;

public interface IBaseRepository<TEntity> where TEntity : class
{
    IQueryable<TEntity> Query();
    Task<TEntity?> FindAsync(params object[] keyValues);
    Task AddAsync(TEntity entity);
    void Update(TEntity entity);
    void Delete(TEntity entity);
}