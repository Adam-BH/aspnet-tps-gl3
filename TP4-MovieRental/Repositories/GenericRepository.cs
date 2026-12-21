using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using MovieRental.Data;

namespace MovieRental.Repositories;

// Code commun à toutes les entités. Le DbContext de base n'est pas enregistré dans le conteneur :
// ce sont les classes dérivées qui fixent le contexte à utiliser (Q1).
public abstract class GenericRepository<T> : IGenericRepository<T> where T : class
{
    protected readonly DbSet<T> Set;

    protected GenericRepository(DbContext context) => Set = context.Set<T>();

    public Task<List<T>> GetAllAsync() => Set.AsNoTracking().ToListAsync();

    public async Task<T?> GetByIdAsync(object id) => await Set.FindAsync(id);

    public Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate)
        => Set.AsNoTracking().Where(predicate).ToListAsync();

    public async Task AddAsync(T entity) => await Set.AddAsync(entity);

    public void Update(T entity) => Set.Update(entity);

    public void Remove(T entity) => Set.Remove(entity);

    public IQueryable<T> Query() => Set.AsNoTracking();
}

// Entités du catalogue (Movie, Genre)
public class CatalogRepository<T> : GenericRepository<T> where T : class
{
    public CatalogRepository(CatalogDbContext context) : base(context) { }
}

// Entités de la location (Customer, Rental)
public class RentalRepository<T> : GenericRepository<T> where T : class
{
    public RentalRepository(RentalDbContext context) : base(context) { }
}
