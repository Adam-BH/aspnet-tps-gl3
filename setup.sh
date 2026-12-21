#!/usr/bin/env bash
# Linux : démarre SQL Server et MongoDB (Docker), génère et applique les migrations.
# Usage : ./setup.sh                puis  ./run.sh TP2 | TP3 | TP4
#         ./setup.sh --scenario     migrations + scénario du TP4 (écrit Compte-rendu/trace-tp4.txt)
set -euo pipefail
cd "$(dirname "$0")"

# Mots de passe locaux générés au premier lancement (.env est ignoré par Git)
if [ ! -f .env ]; then
  printf 'SA_PASSWORD=Sa1_%s\nADMIN_PASSWORD=Adm1_%s\n' "$(openssl rand -hex 8)" "$(openssl rand -hex 6)" > .env
  chmod 600 .env
fi
source .env

start() { docker start "$1" >/dev/null 2>&1 || docker run -d --name "$@" >/dev/null; }
start gl3-sqlserver -e ACCEPT_EULA=Y -e "MSSQL_SA_PASSWORD=$SA_PASSWORD" -p 1433:1433 mcr.microsoft.com/mssql/server:2022-latest
start gl3-mongo -p 27017:27017 mongo:7

echo "Attente de SQL Server..."
for _ in $(seq 60); do
  docker logs gl3-sqlserver 2>&1 | grep -q "Recovery is complete" && break
  sleep 2
done

source ./env.sh
dotnet tool restore

migrate() { # projet, contexte, dossier, nom
  if [ ! -d "$1/Migrations/$3" ]; then
    dotnet ef migrations add "$4" --project "$1" --context "$2" --output-dir "Migrations/$3"
  fi
  dotnet ef database update --project "$1" --context "$2"
}
use_tp Tp2
migrate TP2-EFCore-CRUD    ApplicationDbContext Catalog InitialCreate
migrate TP2-EFCore-CRUD    RentalDbContext      Rental  InitialRental
use_tp Tp3
migrate TP3-Relations-Seed ApplicationDbContext Catalog SeedCatalog
migrate TP3-Relations-Seed RentalDbContext      Rental  SeedRental
if [ -d TP4-MovieRental ]; then
  migrate TP4-MovieRental CatalogDbContext     Catalog  InitialCatalog
  migrate TP4-MovieRental RentalDbContext      Rental   InitialRental
  migrate TP4-MovieRental AppIdentityDbContext Identity InitIdentity
fi

if [ "${1:-}" = "--scenario" ]; then
  dotnet build TP4-MovieRental
  (cd TP4-MovieRental && exec dotnet run --no-build) > /tmp/tp4.log 2>&1 &
  pid=$!
  trap 'pkill -P $pid 2>/dev/null || true; kill $pid 2>/dev/null || true' EXIT
  for _ in $(seq 30); do curl -s -o /dev/null http://localhost:5004 && break; sleep 1; done
  python3 TP4-MovieRental/scenario.py | tee Compte-rendu/trace-tp4.txt
fi
echo "Terminé. Compte admin du TP4 : admin@movierental.tn, mot de passe dans .env"
