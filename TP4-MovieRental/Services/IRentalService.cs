using MovieRental.ViewModels;

namespace MovieRental.Services;

public interface IRentalService
{
    Task<OperationResult> RentAsync(int movieId, int customerId);
    Task<List<RentalHistoryVm>> GetRentalHistoryAsync(int customerId);
    Task<RentalHistoryVm?> GetRentalDetailsAsync(int rentalId, int customerId);

    Task<List<RentalHistoryVm>> GetLastRentalsAsync(int customerId, int n);   // n°9
    Task<List<MostRentedVm>> GetMostRentedMoviesAsync(int top);               // n°10
    Task<double> GetAverageRentalsPerCustomerAsync();                         // n°12
}
