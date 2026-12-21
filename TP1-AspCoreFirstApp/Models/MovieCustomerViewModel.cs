namespace AspCoreFirstApp.Models;

// ViewModel : regroupe tout ce dont la page Details a besoin (un film + ses clients)
public class MovieCustomerViewModel
{
    public Movie Movie { get; set; } = new();
    public List<Customer> Customers { get; set; } = new();
}
