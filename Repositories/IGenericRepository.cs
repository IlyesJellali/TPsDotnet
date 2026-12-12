using System.Linq.Expressions;

namespace AspCoreCinemaTP4.Repositories
{
    public interface IGenericRepository<T> where T : class
    {
        Task<List<T>> GetAllAsync();
        Task<T?> GetByIdAsync(object id);
        Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate);
        Task AddAsync(T entity);
        void Update(T entity);
        void Remove(T entity);

        // pour écrire les requêtes LINQ dans les services (lecture seule)
        IQueryable<T> Query();

        // c'est le service qui décide quand enregistrer (voir Q2)
        Task<int> SaveChangesAsync();
    }
}
