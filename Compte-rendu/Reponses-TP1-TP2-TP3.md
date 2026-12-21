# Réponses aux questions : TP1, TP2 et TP3

Frameworks de développement, GL3, 2026-2027

## TP1 : MVC et routage

**1. ByRelease.** `/Movie/released/2020/03` est servie par attribut (`MovieController.ByRelease`). La version conventionnelle est déclarée dans `Program.cs` (route `MovieByRelease`, contrôleur `ReleaseController`) sur `/films/released/2020/03`. Les deux routes ont des URL différentes, car deux actions sur la même URL provoqueraient une `AmbiguousMatchException`.

**2. Sans le mois.** Si `month` est obligatoire, `/Movie/released/2020` ne correspond à aucune route : réponse 404. On le rend optionnel avec `?` dans la route (`{month:int:range(1,12)?}`) et un paramètre nullable dans l'action (`int? month`).

**3. Contraintes.** La route est `released/{year:int:length(4)}/{month:int:range(1,12)?}`.

| URL | Réponse |
|---|---|
| `/Movie/released/2020/03` | 200, « Films sortis en 03/2020 » |
| `/Movie/released/2020` | 200, « Films sortis en 2020 » |
| `/Movie/released/20/03` | 404 (année sur 2 chiffres) |
| `/Movie/released/2020/13` | 404 (mois hors limites) |

**4. MapControllers() et MapControllerRoute().** `MapControllers()` active uniquement les routes déclarées par attributs. `MapControllerRoute()` ajoute une règle globale et active aussi les routes par attributs. L'appel à `MapControllers()` n'est donc pas obligatoire ici, mais il rend l'intention explicite. Une action qui a un attribut de route n'est plus accessible par la route conventionnelle.

| Critère | Par attributs | Conventionnel |
|---|---|---|
| Lisibilité | l'URL est à côté de l'action | toutes les règles sont dans `Program.cs` |
| Granularité | contraintes propres à chaque action | une règle pour tous les contrôleurs |
| Maintenance | plus d'attributs à écrire | peu de code, mais l'ordre des routes compte |
| Usage | API REST, URL précises | sites MVC avec vues |

**5. Pourquoi un ViewModel ?** Une vue n'accepte qu'une seule directive `@model`, car elle est compilée en une classe `RazorPage<TModel>` avec un seul type. Le ViewModel regroupe le film et ses clients dans un seul objet typé, vérifié à la compilation, sans modifier les entités.

## TP2 : EF Core et CRUD

**Include.** Sans `Include(m => m.Genre)`, la propriété `Genre` reste `null` et le nom du genre ne s'affiche pas. Avec `Include`, EF Core fait une jointure dans la même requête.

**Tri et pagination.** `Index` reçoit `sortOrder`, `page` et `pageSize`. Les clauses sont ajoutées à l'`IQueryable` avant `ToListAsync()` : SQL Server ne renvoie que la page demandée (`OFFSET ... FETCH`). Un tri secondaire sur `Id` garde un ordre stable d'une page à l'autre.

**Deux DbContext.** Chaque contexte a sa base et son historique de migrations. `Rental.MovieId` est une référence logique : une clé étrangère entre deux bases est impossible. Il faut utiliser `DbContextOptions<T>` générique, sinon le conteneur ne sait pas quelles options donner à chaque contexte.

**MongoDB : changements constatés.**

| | SQL Server et EF Core | MongoDB |
|---|---|---|
| Schéma | fixe, défini par les tables | souple, chaque document peut avoir ses champs |
| Relations | clés étrangères et jointures | référence simple (`MovieId`), sans contrainte |
| Transactions | automatiques dans `SaveChanges` | atomicité par document ; multi-documents avec un replica set |
| Migrations | `dotnet ef migrations` | aucune, le code doit accepter les anciens documents |
| Suivi des modifications | oui (`ChangeTracker`) | non, chaque opération est envoyée directement |

## TP3 : relations, seed et deux bases

**DeleteBehavior.** La relation Genre-Movie est en `Restrict` : on ne peut pas supprimer un genre qui contient des films. Par convention, une clé étrangère obligatoire donnerait `Cascade` et supprimerait les films. Même choix pour Customer-Rental, afin de garder l'historique.

**Include ou Select.** Le SQL des deux solutions est affiché sur `/Customer/Sql` et dans la console (`LogTo`). Les deux font une jointure avec `MembershipTypes`. `Include` lit toutes les colonnes des deux tables et crée des entités complètes. `Select` ne lit que les quatre colonnes affichées, ce qui est plus léger pour une liste.

**AsNoTracking().** Le SQL est le même. EF Core ne garde pas les entités dans le `ChangeTracker`, donc la lecture consomme moins de mémoire, mais un `SaveChanges()` n'enregistrerait pas leurs modifications. Une projection vers un ViewModel n'est jamais suivie.

**ModelState.** `ViewBag.Errors` rassemble dans une liste les erreurs de tous les champs : validation (`[Required]`, `[EmailAddress]`) et liaison (texte dans un champ numérique). Exemple avec un nom vide, l'e-mail « zz » et l'abonnement « abc » : « Le nom est obligatoire. », « L'adresse e-mail n'est pas valide. », « La valeur « abc » n'est pas valide pour Type d'abonnement. »

**Location sur deux bases.** `Movie.IsAvailable` et `Rental` sont dans deux bases, donc deux `SaveChanges` et pas de transaction commune. `RentalService` procède ainsi :

1. il passe `IsAvailable` à `false`. L'attribut `[ConcurrencyCheck]` ajoute l'ancienne valeur dans le `WHERE` : si un autre client a déjà loué le film, `DbUpdateConcurrencyException` est levée et la location est refusée ;
2. il crée la ligne `Rental` ;
3. si l'étape 2 échoue, il remet `IsAvailable` à `true` (compensation).

**Avis MongoDB.** Les champs vides ne sont pas enregistrés (`[BsonIgnoreIfNull]`), donc deux avis peuvent avoir une structure différente. La moyenne est calculée par MongoDB (`$match` puis `$group`). Si MongoDB est arrêté, la page du film s'affiche quand même, avec un message à la place des avis.
