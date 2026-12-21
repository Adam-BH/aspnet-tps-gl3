namespace MovieRental.ViewModels;

public class RentalHistoryVm
{
    public int RentalId { get; set; }
    public string MovieTitle { get; set; } = "";
    public DateTime RentedAt { get; set; }
}

public class GenreCountVm
{
    public string GenreName { get; set; } = "";
    public int MovieCount { get; set; }
}

public class MostRentedVm
{
    public string Title { get; set; } = "";
    public int RentalCount { get; set; }
}

public class StatsVm
{
    public List<GenreCountVm> MoviesByGenre { get; set; } = new();
    public List<MostRentedVm> MostRented { get; set; } = new();
    public List<MovieListItemVm> NeverRented { get; set; } = new();
    public double AverageRentalsPerCustomer { get; set; }
}

public class UserListItemVm
{
    public string Email { get; set; } = "";
    public string City { get; set; } = "";
}
