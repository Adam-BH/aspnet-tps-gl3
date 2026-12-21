using MovieRental.Data;

namespace MovieRental.Repositories;

// Une unité de travail par base : les services décident du moment de l'enregistrement (Q2)
public interface ICatalogUnitOfWork
{
    Task<int> SaveChangesAsync();
}

public interface IRentalUnitOfWork
{
    Task<int> SaveChangesAsync();
}

public class CatalogUnitOfWork : ICatalogUnitOfWork
{
    private readonly CatalogDbContext _context;
    public CatalogUnitOfWork(CatalogDbContext context) => _context = context;
    public Task<int> SaveChangesAsync() => _context.SaveChangesAsync();
}

public class RentalUnitOfWork : IRentalUnitOfWork
{
    private readonly RentalDbContext _context;
    public RentalUnitOfWork(RentalDbContext context) => _context = context;
    public Task<int> SaveChangesAsync() => _context.SaveChangesAsync();
}
