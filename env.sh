# Chaînes de connexion pour SQL Server sous Docker (remplacent LocalDB, réservé à Windows)
source "$(dirname "${BASH_SOURCE[0]}")/.env"
_c() { echo "Server=localhost,1433;Database=$1;User Id=sa;Password=$SA_PASSWORD;TrustServerCertificate=True"; }
export ConnectionStrings__CatalogConnection="$(_c Tp4CinemaDb)"
export ConnectionStrings__RentalConnection="$(_c Tp4RentalDb)"
export ConnectionStrings__IdentityConnection="$(_c Tp4IdentityDb)"
export Admin__Password="$ADMIN_PASSWORD"
use_tp() { # TP2 et TP3 ont les mêmes noms de connexion, mais pas les mêmes bases
  export ConnectionStrings__DefaultConnection="$(_c "$1CinemaDb")"
  export ConnectionStrings__DefaultConnection2="$(_c "$1RentalDb")"
}
