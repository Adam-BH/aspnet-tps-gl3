namespace MovieRental.Services;

// Résultat d'une opération métier : succès, ou message d'erreur à afficher
public record OperationResult(bool Success, string? Error = null)
{
    public static OperationResult Ok() => new(true);
    public static OperationResult Fail(string error) => new(false, error);
}
