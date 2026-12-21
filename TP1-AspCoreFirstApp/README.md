# TP1 — ASP.NET Core MVC et systèmes de routage

Frameworks de développement — Travaux Pratiques. ASP.NET Core MVC on **.NET 8**.

## Prérequis

| Outil | Vérifier |
|---|---|
| .NET 8 SDK | `dotnet --list-sdks` → `8.0.x` |
| VS Code + **C# Dev Kit** | Extensions (`Ctrl+Shift+X`) |

## Lancer le projet

```bash
cd ~/REPOS/TPs/ASPNET/TP1-AspCoreFirstApp
code .            # ouvrir dans VS Code
dotnet watch      # lance l'app + recharge auto à chaque sauvegarde
```

Puis ouvrir :

- http://localhost:5000 — page d'accueil
- http://localhost:5000/Movie/Index — liste des films
- http://localhost:5000/Movie/Edit/1 — test du paramètre `id`

> Utilisez **http** (pas https) : sous Linux le certificat de dev n'est pas approuvé par le navigateur.

## Commandes utiles

| Commande | Rôle |
|---|---|
| `dotnet build` | Compile seulement (erreurs avec fichier + ligne) |
| `dotnet run` | Compile puis lance le serveur |
| `dotnet watch` | Lance + hot reload (à utiliser pendant le TP) |
| `Ctrl+C` | Arrêter le serveur |
| `dotnet clean` | Supprime `bin/` et `obj/` si quelque chose bloque |
| `dotnet add package <Nom>` | Ajouter un package NuGet |
| **F5** dans VS Code | Lancer avec le débogueur (points d'arrêt) |

## Structure

```
Program.cs             → démarrage + routage (MapControllerRoute / MapControllers)
Controllers/           → MovieController.cs
Models/                → Movie.cs (+ Customer, MovieCustomerViewModel à créer)
Views/Movie/           → Index.cshtml  (1 dossier par contrôleur, 1 fichier par action)
Views/Shared/          → _Layout.cshtml (menu, CSS commun)
wwwroot/               → CSS / JS / images
```

**Règle des vues :** `MovieController.Index()` → `Views/Movie/Index.cshtml`.

## Routage — à retenir

- `app.MapControllerRoute(...)` → **routage conventionnel** : une règle globale
  `{controller=Home}/{action=Index}/{id?}` dans `Program.cs`.
- `app.MapControllers()` → **routage par attributs** : `[Route]`, `[HttpGet]`… sur le contrôleur/l'action.
- Contraintes : `{year:int:length(4)}`, `{month:int:range(1,12)}`, paramètre optionnel : `{month?}`.

## Exercices « C'est à vous »

- [ ] 1. `ByRelease(year, month)` sur `/Movie/released/2020/03` (conventionnel + attributs)
- [ ] 2. Tester sans le mois → rendre `month` optionnel
- [ ] 3. Contraintes `int:length(4)` et `int:range(1,12)`
- [ ] 4. Réécrire Index / Edit / ByRelease en routage par attributs ; rôle de `MapControllers()`
- [ ] 5. `MovieCustomerViewModel` + action `Details(int id)` + vue
- [ ] 6. `CustomerDetails(int id)` → nom ou « Client introuvable »
- [ ] 7. Vues Razor stylées (tableau centré, détails alignés)

## Git

```bash
git add -A && git commit -m "TP1: exercice X"
```
