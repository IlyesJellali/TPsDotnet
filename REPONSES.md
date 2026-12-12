# Réponses TP4

## I. Architecture en couches

### Q1. InvalidOperationException à la résolution du repository

Avec `AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>))`, le constructeur de `GenericRepository<T>` demande un `DbContext`. Or dans Program.cs on n'enregistre que `CatalogDbContext` et `RentalDbContext`, jamais le type de base `DbContext`. Le conteneur ne sait donc pas quoi injecter et on obtient (en Development, dès le démarrage) :

```
Error while validating the service descriptor 'ServiceType: AspCoreCinemaTP4.Services.IGenreService ...':
Unable to resolve service for type 'Microsoft.EntityFrameworkCore.DbContext' while attempting to activate
'AspCoreCinemaTP4.Repositories.GenericRepository`1[AspCoreCinemaTP4.Models.Genre]'.
```

Et même si on enregistrait `DbContext` en le faisant pointer vers un des deux contextes, ce serait faux pour la moitié des entités : `Genre` et `Movie` sont dans `CatalogDbContext`, alors que `Customer`, `MembershipType` et `Rental` sont dans `RentalDbContext`. Un seul `GenericRepository<T>` ne peut pas savoir dans quelle base aller.

Solution choisie : un paramètre de type en plus, `GenericRepository<TContext, T>`, et un enregistrement par entité :

```csharp
builder.Services.AddScoped<IGenericRepository<Genre>, GenericRepository<CatalogDbContext, Genre>>();
builder.Services.AddScoped<IGenericRepository<Customer>, GenericRepository<RentalDbContext, Customer>>();
builder.Services.AddScoped<IGenericRepository<MembershipType>, GenericRepository<RentalDbContext, MembershipType>>();
builder.Services.AddScoped<IGenericRepository<Rental>, GenericRepository<RentalDbContext, Rental>>();
builder.Services.AddScoped<IMovieRepository, MovieRepository>(); // MovieRepository : GenericRepository<CatalogDbContext, Movie>
```

Les services continuent à demander `IGenericRepository<Genre>` sans savoir dans quelle base est le genre, c'est Program.cs qui fait le lien.

Comparaison avec des repositories spécifiques par contexte (`ICatalogRepository<T>`, `IRentalRepository<T>`) : ça marche aussi et ça permet de garder un enregistrement générique ouvert par contexte, mais il faut deux interfaces et deux classes presque identiques, et le service doit savoir lui-même dans quel contexte se trouve l'entité. Avec `TContext`, le code n'est écrit qu'une fois. L'inconvénient de notre solution, c'est qu'il faut ajouter une ligne dans Program.cs pour chaque nouvelle entité.

### Q2. Où appeler SaveChangesAsync() ?

Pas dans `AddAsync`/`Update`/`Remove` du repository : sinon chaque opération serait enregistrée seule, et on ne pourrait pas faire plusieurs changements dans une même transaction.

On l'appelle dans le service : le repository expose `SaveChangesAsync()` et c'est le service qui décide quand enregistrer, une fois que toutes les modifications d'une opération métier sont faites. Comme les repositories d'un même contexte partagent le même `DbContext` (scoped), un seul `SaveChangesAsync()` enregistre tout en une transaction.

Une classe Unit of Work serait plus propre si un service utilisait beaucoup de repositories du même contexte (un seul `uow.SaveChangesAsync()`). Mais elle ne règle pas le cas de nos deux bases : il n'y a pas de transaction commune entre `CatalogDbContext` et `RentalDbContext` (voir la location, avec la compensation).

### Q3. Pourquoi IReviewRepository n'hérite pas de IGenericRepository<T> ?

`GenericRepository` est fait pour EF Core : il utilise un `DbContext`, un `DbSet<T>`, `FindAsync` avec une clé, `Update`/`Remove` avec le suivi des changements et `SaveChangesAsync`. MongoDB n'a rien de tout ça : on passe par une `IMongoCollection<T>`, l'identifiant est un `ObjectId` en string, chaque `InsertOne` est enregistré tout de suite (pas de SaveChanges) et il n'y a pas de suivi des entités. Hériter de l'interface générique obligerait à écrire des méthodes qui ne veulent rien dire (`SaveChangesAsync`, `Update` sans tracking) ou qui lancent des exceptions. On a donc une interface à part avec seulement ce dont on a besoin : `GetByMovieAsync`, `AddAsync`, `GetSummaryAsync` (moyenne).

### Requête 4 : SQL généré (ToQueryString)

Films disponibles du genre Action, triés par nom, page 3 avec 5 films par page :

```sql
DECLARE @genreId uniqueIdentifier = '84ca0bcd-082c-49cb-aa77-ea2f1f5f8285';
DECLARE @p int = 10;
DECLARE @p2 int = 5;

SELECT [m0].[Id], [m0].[GenreId], [m0].[IsAvailable], [m0].[Name], [m0].[RowVersion], [g].[Id], [g].[Name]
FROM (
    SELECT [m].[Id], [m].[GenreId], [m].[IsAvailable], [m].[Name], [m].[RowVersion]
    FROM [Movies] AS [m]
    WHERE [m].[IsAvailable] = CAST(1 AS bit) AND [m].[GenreId] = @genreId
    ORDER BY [m].[Name], [m].[Id]
    OFFSET @p ROWS FETCH NEXT @p2 ROWS ONLY
) AS [m0]
INNER JOIN [Genres] AS [g] ON [m0].[GenreId] = [g].[Id]
ORDER BY [m0].[Name], [m0].[Id]
```

La pagination est la ligne `OFFSET @p ROWS FETCH NEXT @p2 ROWS ONLY` : `Skip(10)` devient `OFFSET 10` et `Take(5)` devient `FETCH NEXT 5`. Le filtre, le tri et la pagination sont faits par SQL Server, et seuls les 5 films de la page arrivent dans l'application. (Le SQL s'affiche aussi en bas de la page `/Movie/Available` en développement : [capture](captures/11-sql-requete4.png).)

### Version avec ToList() trop tôt

```csharp
var allMovies = await _movies.Query().Include(m => m.Genre).ToListAsync(); // trop tôt
var page = allMovies.Where(m => m.IsAvailable && m.GenreId == genreId)
                    .OrderBy(m => m.Name).Skip(10).Take(5).ToList();
```

SQL envoyé :

```sql
SELECT [m].[Id], [m].[GenreId], [m].[IsAvailable], [m].[Name], [m].[RowVersion], [g].[Id], [g].[Name]
FROM [Movies] AS [m]
INNER JOIN [Genres] AS [g] ON [m].[GenreId] = [g].[Id]
```

Il n'y a plus de `WHERE`, ni de `ORDER BY`, ni de `OFFSET/FETCH`. Tant qu'on reste sur un `IQueryable`, l'exécution est différée : EF Core construit la requête et ne l'envoie qu'au `ToListAsync()` final, donc tout se retrouve dans le SQL. `ToList()` force l'exécution immédiate : toute la table `Movies` (avec les genres) est chargée en mémoire, puis le `Where`, le `OrderBy` et le `Skip/Take` sont faits en C# (LINQ to Objects). Le résultat affiché est le même, mais avec beaucoup de films c'est beaucoup plus lent et ça consomme de la mémoire. On peut comparer les deux sur `/Movie/Available` en choisissant « ToList() trop tôt » ([capture](captures/12-sql-tolist-trop-tot.png)).

### Q4. Historique des locations sur deux contextes

`Rental` est dans `CinemaRentalDbTp4` (via `RentalDbContext`) et `Movie` dans `CinemaDbTp4` (via `CatalogDbContext`). Une requête LINQ est traduite par un seul `DbContext`, en un seul SQL envoyé sur une seule connexion. Un `join` entre `_rentalDb.Rentals` et `_catalogDb.Movies` mélange deux contextes : EF Core ne peut pas le traduire (il lève une exception), et de toute façon SQL Server ne pourrait pas faire la jointure puisque ce sont deux bases sur deux connexions différentes.

Stratégie en deux requêtes (`RentalService.GetRentalHistoryAsync`) :
1. on récupère les locations du client dans la base des locations ;
2. on récupère en une seule fois les films concernés : `Where(m => ids.Contains(m.Id))`, ce qui donne un `WHERE [m].[Id] IN (...)` ;
3. on assemble en mémoire avec un dictionnaire `Id -> Name`.

Le risque à éviter est le N+1 : faire une boucle sur les locations et une requête `FirstOrDefault` sur `Movies` pour chaque location. Pour un client qui a 50 locations, ça ferait 51 requêtes au lieu de 2. Le même principe est utilisé pour les requêtes 10 (films les plus loués) et 11 (films jamais loués).

### Q5. MovieService enregistré en singleton

En Development, l'application ne démarre même pas :

```
Cannot consume scoped service 'AspCoreCinemaTP4.Repositories.IMovieRepository'
from singleton 'AspCoreCinemaTP4.Services.IMovieService'.
```

Un singleton est créé une seule fois pour toute la durée de l'application. S'il reçoit un service scoped (le repository, donc le `DbContext`), il le garde pour toujours : c'est une captive dependency. Le `DbContext`, qui devrait durer une requête, serait partagé par toutes les requêtes et tous les utilisateurs. Or `DbContext` n'est pas thread-safe : deux requêtes en même temps donnent l'erreur « A second operation was started on this context instance », et son cache de suivi grossit sans arrêt et garde des données périmées. En Development, ASP.NET Core vérifie les durées de vie au démarrage (ValidateScopes) et refuse ce cas. En Production cette vérification n'est pas faite et on aurait ces bugs au hasard. Règle : un service ne doit dépendre que de services qui vivent au moins aussi longtemps que lui, donc nos services sont scoped.

## II. Identity

### Q6. Où placer Identity ?

Dans un troisième contexte, `AppIdentityDbContext`, avec sa propre base `CinemaIdentityDbTp4`. `CatalogDbContext` s'occupe du catalogue (films, genres) et `RentalDbContext` de la location (clients, abonnements, locations). Les comptes utilisateurs et les rôles sont une autre responsabilité : la sécurité. Si on les mettait dans le catalogue ou dans les locations, ce contexte devrait hériter de `IdentityDbContext`, ses migrations mélangeraient les tables `AspNet*` avec les tables métier, et chaque changement d'Identity toucherait une base qui n'a rien à voir. Avec un contexte dédié, chaque contexte garde une seule responsabilité et son propre historique de migrations.

### CustomerId sans clé étrangère

`ApplicationUser` est dans la base Identity et `Customer` dans la base des locations. Une clé étrangère SQL ne peut référencer qu'une table de la même base, donc `CustomerId` est une simple colonne `int` (référence logique, comme `Rental.MovieId` au TP3). C'est le code qui garantit le lien (création à l'inscription, puis vérification à la location).

### Tables AspNet* et colonne City

`dotnet ef database update --context AppIdentityDbContext` a créé la base `CinemaIdentityDbTp4` avec les 7 tables d'Identity : `AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`, `AspNetRoleClaims`, `AspNetUserLogins` et `AspNetUserTokens`. Les tables et les colonnes de `AspNetUsers` (dont `City` en nvarchar(100) et `CustomerId` en int) se voient sur cette [capture](captures/01-tables-aspnet.png), prise avec `sqlcmd`. Extrait du SQL exécuté par la migration `InitIdentity`, avec nos deux colonnes en plus :

```sql
CREATE TABLE [AspNetUsers] (
    [Id] nvarchar(450) NOT NULL,
    [City] nvarchar(100) NULL,
    [CustomerId] int NULL,
    [UserName] nvarchar(256) NULL,
    [Email] nvarchar(256) NULL,
    ...
    CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
);
```

### Q7. Inverser UseAuthentication() et UseAuthorization()

Testé en inversant les deux lignes dans Program.cs. Avec `UseAuthorization()` avant `UseAuthentication()`, le middleware d'autorisation passe alors que le cookie n'a pas encore été lu : pour lui l'utilisateur est toujours anonyme. Les pages avec `[Authorize]` redirigent vers la page de connexion : on l'a vu sur Mes locations, et aussi sur la page Utilisateurs connecté en admin ([capture](captures/14-q7-utilisateurs-admin.png)). Même la déconnexion ne marche plus : le bouton Déconnexion renvoie lui aussi vers la page de connexion et on reste connecté. On s'est connecté avec un compte client depuis cette page : la connexion réussit, on est renvoyé vers Mes locations... et on retombe sur la page de connexion, en boucle. Les pages anonymes (catalogue, détails) marchent toujours, et la barre du haut affiche quand même « Bonjour etudiant@cinema.tn », parce que l'authentification est faite juste après, avant d'afficher la vue ([capture](captures/13-q7-ordre-inverse.png)). Il faut donc l'ordre : `UseRouting`, `UseAuthentication`, `UseAuthorization`, puis les endpoints.

### Mot de passe de l'admin (User Secrets)

Les rôles `Admin` et `Customer` et le compte admin sont créés au démarrage par `Data/IdentitySeeder.cs` s'ils n'existent pas. L'e-mail est dans `appsettings.json` (`AdminAccount:Email`), mais le mot de passe n'est ni dans le code ni dans un fichier versionné. Il est dans les User Secrets (stockés dans le profil Windows, hors du dépôt) :

```powershell
dotnet user-secrets set "AdminAccount:Password" "MonMotDePasse1"
```

On le lit comme n'importe quelle configuration, car en Development `WebApplication.CreateBuilder` charge automatiquement les User Secrets :

```csharp
var email = config["AdminAccount:Email"];
var password = config["AdminAccount:Password"];
```

En production on utiliserait une variable d'environnement `AdminAccount__Password`.

### Q8. Inscription : deux écritures dans deux bases

L'utilisateur est créé dans la base Identity, puis le `Customer` dans la base des locations. Il n'y a pas de transaction commune : si la deuxième écriture échoue, l'utilisateur existe et peut se connecter, mais il n'a pas de client, donc il ne pourrait pas louer.

- Compensation : si la création du client échoue, on supprime l'utilisateur (`DeleteAsync`) et on affiche une erreur. Mais la suppression peut échouer elle aussi, et l'utilisateur doit tout recommencer pour un problème qui n'est pas de sa faute.
- Création paresseuse : on accepte l'utilisateur sans client, et le client est créé à la première location s'il n'existe pas.

On a choisi la création paresseuse, qui est plus robuste : l'inscription essaie quand même de créer le client tout de suite (`Register.cshtml.cs`), mais si ça échoue l'erreur est seulement journalisée. Ensuite `CustomerService.GetOrCreateCustomerIdAsync`, appelé à chaque location, vérifie que le client existe, sinon le crée et met à jour `ApplicationUser.CustomerId`. Il reprend aussi un client qui aurait le même e-mail (si l'inscription s'est arrêtée entre la création du client et la mise à jour de l'utilisateur), pour ne pas créer de doublon. Aucune panne ne bloque définitivement un compte.

Remarque : l'énoncé dit de créer le client « dans le catalogue », mais depuis le TP3 `Customer` appartient au contexte de location, c'est donc là qu'il est créé.

### Q9. Non connecté vs connecté sans le rôle Admin

Sur `/Genre/Create` (`[Authorize(Roles = "Admin")]`) :
- non connecté : `302 Found` vers `/Identity/Account/Login?ReturnUrl=%2FGenre%2FCreate`. C'est le « challenge » (équivalent d'un 401 : on ne sait pas qui vous êtes) ;
- connecté avec le rôle Customer : `302 Found` vers `/Identity/Account/AccessDenied?ReturnUrl=%2FGenre%2FCreate`, qui affiche la page « Access denied ». C'est le « forbid » (équivalent d'un 403 : on sait qui vous êtes, mais vous n'avez pas le droit).

Avec l'authentification par cookie, ASP.NET Core transforme les 401 et 403 en redirections, pour que le navigateur affiche une page. Une Web API avec un jeton JWT renverrait directement 401 et 403.

### Q10. Deux clients louent le même film en même temps

Scénario sans protection :
1. Le client A lit le film 3 : `IsAvailable = true`.
2. Le client B lit le film 3 : `IsAvailable = true`.
3. A passe `IsAvailable` à false, enregistre, et sa location est créée.
4. B passe aussi `IsAvailable` à false, enregistre (`UPDATE Movies SET IsAvailable = 0 WHERE Id = 3`, qui modifie bien une ligne), et sa location est créée aussi.

Le film est loué deux fois, et quand l'un des deux le rend, il redevient disponible alors que l'autre l'a encore.

Protection : `Movie` a une colonne `[Timestamp] public byte[] RowVersion`, que SQL Server change à chaque modification de la ligne. EF Core l'ajoute dans le WHERE :

```sql
UPDATE [Movies] SET [IsAvailable] = 0
WHERE [Id] = @p0 AND [RowVersion] = @p1;
```

À l'étape 4, la version lue par B n'est plus la bonne (A a modifié la ligne), donc 0 ligne est modifiée et EF Core lance une `DbUpdateConcurrencyException`. `RentalService.RentAsync` l'attrape : la location de B n'est pas créée et il voit le message « Ce film vient d'être loué par quelqu'un d'autre. Réessayez. ». S'il réessaie, il voit que le film n'est plus disponible.

### Q11. Lire la location d'un autre client

Première version de l'action :

```csharp
public async Task<IActionResult> Details(int id)
{
    var vm = await _rentals.GetRentalDetailsAsync(id); // aucun contrôle
    return vm is null ? NotFound() : View(vm);
}
```

Un client connecté qui ouvre `/Rental/Details/1`, puis change l'URL en `/Rental/Details/2`, voit la location d'un autre client avec son nom et son e-mail. `[Authorize]` vérifie seulement qu'il est connecté, pas que la location lui appartient. Cacher le lien dans la vue ne suffit pas non plus.

Correction : le service ne renvoie la location que si elle appartient au client connecté (`RentalService.GetRentalDetailsAsync(rentalId, ownerCustomerId)`), le filtre est dans la requête :

```csharp
if (ownerCustomerId.HasValue)
    query = query.Where(r => r.CustomerId == ownerCustomerId.Value);
```

Le contrôleur passe le `CustomerId` de l'utilisateur connecté (`null` seulement pour l'admin, qui peut tout voir). Si la location appartient à quelqu'un d'autre, on renvoie 404 (et pas 403) pour ne même pas dire que la location existe.

Cette faille s'appelle IDOR (Insecure Direct Object Reference), qui fait partie de la catégorie « Broken Access Control » de l'OWASP Top 10.

## III. Scénario

| N° | Scénario | Résultat attendu | Capture |
|---|---|---|---|
| 1 | Anonyme ouvre le catalogue | Liste affichée, pas de lien « Mes locations » | [capture](captures/03-scenario1-catalogue.png) |
| 2 | Anonyme tente /Rental/MesLocations | Redirection vers la connexion | [capture](captures/04-scenario2-redirection.png) |
| 3 | Inscription avec ville | Utilisateur + client créés | [capture](captures/05-scenario3-inscription.png) |
| 4 | Client loue un film disponible | Location créée, film indisponible | [capture](captures/06-scenario4-location.png) |
| 5 | Même client loue le même film | Refus avec message métier | [capture](captures/07-scenario5-refus.png) |
| 6 | Client tente Genre/Create | Accès refusé | [capture](captures/08-scenario6-acces-refuse.png) |
| 7 | Admin crée un genre | Succès | [capture](captures/09-scenario7-genre-cree.png) |
| 8 | Admin ouvre la liste des utilisateurs | E-mails et villes affichés | [capture](captures/10-scenario8-utilisateurs.png) |

## Ce qui n'a pas marché et comment je l'ai résolu

- L'enregistrement générique de l'énoncé faisait planter le démarrage (`Unable to resolve service for type DbContext`). Résolu avec `GenericRepository<TContext, T>` et un enregistrement par entité (voir Q1).
- Au TP3, rendre un film supprimait la ligne `Rental`. Du coup l'historique des locations, les films les plus loués et les films jamais loués étaient faux (on ne voyait que les locations en cours). On a ajouté `Rental.ReturnedAt` (migration `AddReturnedAtToRental`) : un retour remplit la date au lieu de supprimer la ligne.
- Le nombre de films par genre avec `GroupBy` sur `Movies` oubliait les genres sans film. On repart de la liste des genres et on met 0 pour ceux qui ne sont pas dans le résultat du `GroupBy`.
- `AverageAsync()` lance une exception quand il n'y a aucun client. On vérifie d'abord avec `AnyAsync()`.
- `All()` renvoie true sur un genre qui n'existe pas (liste vide), donc `CanDeleteGenreAsync` vérifie d'abord l'existence avec `Any()`.
- `dotnet restore` affichait l'avertissement NU1902 (vulnérabilité de déni de service dans Identity, CVE-2026-136581) pour la version 10.0.15. Les paquets EF Core et Identity sont passés en 10.0.16.
- Avec trois contextes, toutes les commandes `dotnet ef` demandent `--context`, sinon on a « More than one DbContext was found ».
