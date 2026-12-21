# TPs Frameworks de développement (ASP.NET Core MVC, GL3)

| Dossier | Contenu | Branche |
|---|---|---|
| `TP1-AspCoreFirstApp` | MVC, routage, ViewModels | `main` |
| `TP2-EFCore-CRUD` | EF Core, CRUD, tri et pagination, deux DbContext, MongoDB | `main` |
| `TP3-Relations-Seed` | Relations, seed, location sur deux bases, avis MongoDB | `main` |
| `TP4-MovieRental` | Repositories, services LINQ, Identity | `tp4` |
| `Compte-rendu` | Réponses aux questions (TP1 à TP3 sur `main`, TP4 sur `tp4`) | |

## Lancer sous Linux (Docker et .NET 8)

```bash
./setup.sh          # SQL Server, MongoDB, migrations
./run.sh TP4        # ou TP1, TP2, TP3
```

Ports : TP1 5000, TP2 5002, TP3 5003, TP4 5004. `./setup.sh --scenario` déroule en plus le scénario
du TP4 et écrit `Compte-rendu/trace-tp4.txt`.

## Lancer sous Windows (LocalDB et MongoDB)

Les chaînes de connexion de `appsettings.json` utilisent LocalDB. À la racine : `dotnet tool restore`,
puis, dans le dossier du TP, pour chaque contexte :

```bash
dotnet ef migrations add Initial --context ApplicationDbContext --output-dir Migrations/Catalog
dotnet ef database update --context ApplicationDbContext
```

TP2 et TP3 : `ApplicationDbContext`, `RentalDbContext`. TP4 : `CatalogDbContext`, `RentalDbContext`,
`AppIdentityDbContext`.

Mot de passe administrateur du TP4 (jamais dans le code) :

```bash
cd TP4-MovieRental
dotnet user-secrets set "Admin:Password" "<mot de passe>"
```
