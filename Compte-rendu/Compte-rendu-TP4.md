# Compte rendu du TP4

Architecture en couches, Repository générique et Identity. Frameworks de développement, GL3, 2026-2027

L'application suit la règle Controller → Service → Repository → DbContext : aucun contrôleur ne référence un DbContext.

## Partie I : architecture et LINQ

### Q1. InvalidOperationException à la résolution du repository

`GenericRepository<T>` demande un `DbContext` dans son constructeur. Or `AddDbContext<CatalogDbContext>()` et `AddDbContext<RentalDbContext>()` enregistrent les types dérivés, jamais la classe de base `DbContext`. Le conteneur ne peut donc pas créer le repository. Erreur obtenue au démarrage :

```
Unable to resolve service for type 'Microsoft.EntityFrameworkCore.DbContext' while attempting
to activate 'MovieRental.Repositories.GenericRepository`1[MovieRental.Models.Genre]'.
```

Enregistrer `DbContext` vers un des deux contextes ne règle rien : avec `CatalogDbContext`, `Set<Rental>()` échouerait, car `Rental` n'appartient pas à ce modèle.

**Solution retenue : un repository par contexte.** `GenericRepository<T>` devient abstrait et contient tout le code. `CatalogRepository<T>` et `RentalRepository<T>` fixent seulement le contexte. `Program.cs` associe chaque entité au bon :

```csharp
builder.Services.AddScoped<IGenericRepository<Genre>, CatalogRepository<Genre>>();
builder.Services.AddScoped<IGenericRepository<Rental>, RentalRepository<Rental>>();
```

**Comparaison avec `IGenericRepository<T, TContext>`.** Cette alternative permet un seul enregistrement générique, mais chaque service devrait écrire `IGenericRepository<Rental, RentalDbContext>` : la couche Service connaîtrait les DbContext, ce que l'architecture veut éviter. Notre solution demande une ligne d'enregistrement par entité, mais les services ne dépendent que d'`IGenericRepository<T>`.

### Q2. Où appeler SaveChangesAsync() ?

- **Dans le repository** : chaque `AddAsync` ou `Remove` serait validé séparément. On ne pourrait plus regrouper plusieurs modifications dans une transaction.
- **Dans le service, directement sur le DbContext** : le service choisit le bon moment, mais il dépend d'EF Core.
- **Dans un Unit of Work** : c'est le choix retenu. Le service décide quand enregistrer, sans connaître le DbContext.

Il y a deux unités de travail, `ICatalogUnitOfWork` et `IRentalUnitOfWork`, car il y a deux bases. Le DbContext étant scoped, le repository et l'unité de travail partagent la même instance pendant la requête HTTP.

### Q3. Pourquoi IReviewRepository n'hérite pas d'IGenericRepository ?

Le contrat générique est pensé pour EF Core. `Update` et `Remove` modifient l'état d'une entité suivie, puis `SaveChangesAsync` écrit tout. MongoDB n'a ni DbContext ni suivi des modifications : `InsertOneAsync` écrit immédiatement. Il faudrait implémenter des méthodes qui n'ont pas de sens ou lever `NotSupportedException`, ce qui viole les principes de Liskov et de ségrégation des interfaces. `IReviewRepository` expose uniquement les trois opérations utiles : lire les avis d'un film, calculer la moyenne, ajouter un avis.

### Requêtes LINQ

| N° | Méthode | Emplacement |
|---|---|---|
| 1 à 4 | `GetByGenreNameAsync`, `GetAllOrderedAsync`, `GetByGenreIdAsync`, `GetAvailableByGenreAsync` | `MovieService` |
| 5 à 7 | `GetMovieListAsync`, `GetMovieCountByGenreAsync`, `SearchAsync` | `MovieService` |
| 8 | `CanDeleteGenreAsync` | `GenreService` |
| 9, 10, 12 | `GetLastRentalsAsync`, `GetMostRentedMoviesAsync`, `GetAverageRentalsPerCustomerAsync` | `RentalService` |
| 11 | `GetNeverRentedMoviesAsync` | `MovieService` |

### SQL de la requête n°4 et ToList() trop tôt

Le SQL exact est affiché par `/Stats/Sql` (compte admin). Il est aussi enregistré à la fin de `trace-tp4.txt` par `./setup.sh --scenario`.

- **Bonne version.** `Where`, `OrderBy`, `Skip` et `Take` sont appliqués à l'`IQueryable`. Tout est traduit : `WHERE` sur le genre et la disponibilité, `ORDER BY`, puis `OFFSET @p ROWS FETCH NEXT @p ROWS ONLY`. C'est cette dernière clause qui correspond à `Skip`/`Take`.
- **`ToList()` trop tôt.** `_movies.Query().ToList().Where(...).Skip(...).Take(...)` n'envoie qu'un `SELECT ... FROM Movies` sans `WHERE` ni `OFFSET`. Toute la table est chargée, puis filtrée en mémoire.

La différence vient du moment d'exécution. Un `IQueryable` est différé : il décrit la requête sans l'exécuter. `ToList()` l'exécute immédiatement, et la suite devient du LINQ to Objects.

### Q4. Jointure entre Rental et Movie

Une requête LINQ est traduite par un seul DbContext, avec un seul modèle et une seule connexion. `Rental` et `Movie` appartiennent à deux contextes, donc EF Core lève une `InvalidOperationException` si on les combine.

`GetRentalHistoryAsync` utilise deux requêtes :

1. les locations du client dans `RentalDbContext` ;
2. les titres dans `CatalogDbContext`, en une fois : `Where(m => ids.Contains(m.Id))`, chargés dans un dictionnaire.

L'assemblage se fait en mémoire. Le piège à éviter est le « N+1 » : chercher le titre dans la boucle ferait 1 requête pour les locations, puis 1 par location. Avec 100 locations, cela ferait 101 requêtes au lieu de 2.

### Q5. MovieService en singleton

Avec `AddSingleton<IMovieService, MovieService>()`, l'application s'arrête au démarrage en environnement Development :

```
Cannot consume scoped service 'MovieRental.Repositories.IMovieRepository'
from singleton 'MovieRental.Services.IMovieService'.
```

C'est une **captive dependency** : un service à longue durée de vie retient un service à durée plus courte. Le singleton garderait le même repository, donc le même DbContext, pendant toute la vie de l'application. En Production, cette vérification est désactivée par défaut et le problème apparaît plus tard : le DbContext n'est pas thread-safe (« A second operation was started on this context instance... »), son suivi grossit sans cesse et il renvoie des données périmées. Les services qui dépendent d'un DbContext restent donc scoped.

## Partie II : Identity

### Q6. Où placer Identity ?

Dans un troisième contexte, `AppIdentityDbContext`. `CatalogDbContext` gère les films et les genres, `RentalDbContext` les clients et les locations. Les comptes, mots de passe et rôles sont une autre responsabilité. Avec un contexte dédié, les migrations d'Identity restent séparées, la base sensible peut avoir ses propres droits d'accès, et le catalogue ne dépend pas de l'authentification. Inconvénient : l'utilisateur et le client sont dans deux bases, ce qui est traité en Q8.

`ApplicationUser.CustomerId` n'a pas de contrainte de clé étrangère, car SQL Server n'accepte pas de `FOREIGN KEY` vers une autre base. La cohérence est assurée par le code. `Customer` est dans `RentalDbContext` depuis le TP3, le client est donc créé dans cette base.

### Q7. Inverser UseAuthentication et UseAuthorization

Test effectué avec les deux lignes inversées :

- la connexion réussit (302 vers `/`) et la barre de navigation affiche « Bonjour ... » ;
- `/Rental/MesLocations` et `/Genre` redirigent pourtant vers `/Identity/Account/Login`.

`UseAuthorization` s'exécute avant que le cookie soit lu : `HttpContext.User` est encore anonyme et toute action `[Authorize]` est refusée. `UseAuthentication` remplit ensuite `User`, ce qui explique que les vues publiques affichent bien le nom. L'utilisateur connecté est renvoyé sans fin vers la page de connexion.

### Q8. Inscription : deux écritures dans deux bases

Si la création du client échoue après celle de l'utilisateur, le compte existe sans client. Deux stratégies sont possibles :

- **Compensation** : supprimer l'utilisateur si la création du client échoue. La suppression peut elle aussi échouer (coupure, arrêt du serveur), et l'inscription est refusée pour une panne qui ne concerne pas Identity.
- **Création paresseuse** : garder le compte et créer le client quand il devient nécessaire.

**Choix : création paresseuse.** `EnsureCustomerAsync` est appelée à l'inscription, puis de nouveau avant chaque location. Si la première tentative échoue, l'erreur est journalisée et la location suivante répare la situation. La méthode peut être rejouée sans créer de doublon : elle cherche d'abord le client par `UserId`, et un index unique protège la base. Test avec une panne simulée à l'inscription : le compte est créé, puis le client est créé à la première location.

### Compte administrateur

`IdentitySeeder` crée au démarrage les rôles et le compte admin. Le mot de passe est lu par `configuration["Admin:Password"]`, qui vient de User Secrets ou de la variable d'environnement `Admin__Password` :

```bash
dotnet user-secrets set "Admin:Password" "<mot de passe>"
```

Il n'apparaît ni dans le code ni dans `appsettings.json`. S'il manque, un avertissement est affiché et le compte n'est pas créé.

### Q9. Non connecté ou mauvais rôle

| Utilisateur | Notion | Réponse observée sur `/Genre/Create` |
|---|---|---|
| Non connecté | 401, « qui es-tu ? » | 302 vers `/Identity/Account/Login?ReturnUrl=%2FGenre%2FCreate` |
| Client connecté | 403, « tu n'as pas le droit » | 302 vers `/Identity/Account/AccessDenied?ReturnUrl=%2FGenre%2FCreate` |

Avec les cookies, Identity remplace les codes 401 et 403 par des redirections. Une API avec jetons JWT renverrait directement 401 ou 403.

### Q10. Concurrence sur la location

Sans protection :

| Temps | Client A | Client B |
|---|---|---|
| t1 | lit `IsAvailable = true` | |
| t2 | | lit `IsAvailable = true` |
| t3 | écrit `false`, crée sa location | |
| t4 | | écrit `false`, crée sa location |

Le film est loué deux fois, car B se base sur une lecture périmée.

**Protection : `[ConcurrencyCheck]` sur `Movie.IsAvailable`.** L'ancienne valeur est ajoutée au `WHERE` :

```sql
UPDATE [Movies] SET [IsAvailable] = 0 WHERE [Id] = @id AND [IsAvailable] = 1
```

Pour B, aucune ligne n'est modifiée et EF Core lève `DbUpdateConcurrencyException`. Le service l'attrape avant de créer la location et affiche « Ce film vient d'être loué par un autre client. ». Test avec deux requêtes simultanées : une seule location est créée, le second client reçoit ce message.

`RowVersion` détecterait toute modification du film, même un simple changement de nom, et refuserait alors une location valide. `[ConcurrencyCheck]` sur le seul champ utile est plus précis.

Si la création de la location échoue après la réservation, le service remet `IsAvailable` à `true`. Ce cas a été testé avec une panne simulée : le film redevient disponible.

### Q11. Lire la location d'un autre client

Avec une action qui cherche seulement par identifiant (`r => r.Id == id`), un client connecté peut ouvrir `/Rental/Details/1`, puis `/Rental/Details/2`, et lire les locations des autres. `[Authorize]` vérifie qu'il est connecté, pas que la location est à lui.

Cette vulnérabilité s'appelle **IDOR** (Insecure Direct Object Reference), classée dans « Broken Access Control » par l'OWASP.

Correction dans le service, avec un filtre sur le propriétaire :

```csharp
_rentals.FindAsync(r => r.Id == rentalId && r.CustomerId == customerId)
```

`customerId` vient de l'utilisateur connecté, jamais de l'URL. Observé : 200 pour le propriétaire, 404 pour un autre compte. Le 404 évite aussi de révéler que la location existe.

## Partie III : scénario

Trace obtenue en remplaçant SQL Server et MongoDB par des bases en mémoire. La même séquence sur les vraies bases est produite par `./setup.sh --scenario` dans `trace-tp4.txt`.

| N° | Scénario | Résultat observé |
|---|---|---|
| 1 | Anonyme ouvre le catalogue | 200, liste affichée, pas de lien « Mes locations » |
| 2 | Anonyme tente `/Rental/MesLocations` | 302 vers `/Identity/Account/Login` |
| 3 | Inscription avec ville | 302 vers `/`, utilisateur et client créés |
| 4 | Client loue un film disponible | 302 vers `/Rental/MesLocations`, film indisponible |
| 5 | Même client loue le même film | refus : « Ce film n'est pas disponible. » |
| 6 | Client tente `/Genre/Create` | 302 vers `/Identity/Account/AccessDenied` |
| 7 | Admin crée un genre | 302 vers `/Genre`, « Genre créé. » |
| 8 | Admin ouvre la liste des utilisateurs | 200, e-mails et villes affichés |

## Ce qui n'a pas marché et comment je l'ai résolu

- **Repository générique non résolu.** Le conteneur ne connaît pas `DbContext`. Résolu avec un repository par contexte (Q1).
- **LocalDB n'existe pas sous Linux.** SQL Server est lancé dans Docker et les chaînes de connexion sont remplacées par des variables d'environnement (`env.sh`).
- **Moyenne des locations par client.** `Average` sur un `Count` de sous-requête donne un `AVG(SELECT COUNT...)` que SQL Server refuse. Les nombres sont lus en une requête, puis la moyenne est calculée en C#.
- **Genres sans film.** Ils n'apparaissent pas dans un `GROUP BY` sur les films. Le résultat est complété à partir de la liste des genres.
- **Paramètre `page`.** Ce nom de route est réservé par Razor Pages, ajoutées avec Identity. Il est remplacé par `pageNumber`.
