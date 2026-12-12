using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace AspCoreCinemaTP4.Repositories
{
    // TContext dit dans quelle base se trouve T (CatalogDbContext ou RentalDbContext), voir Q1
    public class GenericRepository<TContext, T> : IGenericRepository<T>
        where TContext : DbContext
        where T : class
    {
        protected readonly TContext _context;
        protected readonly DbSet<T> _set;

        public GenericRepository(TContext context)
        {
            _context = context;
            _set = context.Set<T>();
        }

        public Task<List<T>> GetAllAsync() => _set.AsNoTracking().ToListAsync();

        // FindAsync garde l'entité suivie par EF : on peut la modifier puis faire SaveChangesAsync
        public async Task<T?> GetByIdAsync(object id) => await _set.FindAsync(id);

        public Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate) =>
            _set.AsNoTracking().Where(predicate).ToListAsync();

        public async Task AddAsync(T entity) => await _set.AddAsync(entity);

        public void Update(T entity) => _set.Update(entity);

        public void Remove(T entity) => _set.Remove(entity);

        public IQueryable<T> Query() => _set.AsNoTracking();

        public Task<int> SaveChangesAsync() => _context.SaveChangesAsync();
    }
}
