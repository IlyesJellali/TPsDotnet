# Réponses TP1, TP2 et TP3

## TP1

### Question 2

Avec /Movie/released/2020/03 on obtient bien "Films sortis en 03/2020".

Avec /Movie/released/2020 on a une erreur 404. La route attend deux paramètres (year et month), donc elle ne correspond pas quand le mois manque. ASP.NET essaie alors la route default {controller}/{action}/{id?} : il cherche une action "released" dans MovieController avec id = 2020, et comme elle n'existe pas on tombe sur une 404.

Pour rendre month optionnel il faut ajouter un ? après le paramètre dans la route et le déclarer en int? dans l'action :

```csharp
[HttpGet("Movie/released/{year:int:length(4)}/{month:int:range(1,12)?}")]
public IActionResult ByRelease(int year, int? month)
```

Maintenant /Movie/released/2020 affiche "Films sortis en 2020 (tous les mois)".

### Question 4

MapControllers() n'est pas obligatoire ici. On a testé les trois cas :
- seulement MapControllerRoute() : les actions avec attributs et les autres actions marchent
- seulement MapControllers() : seules les actions avec attributs marchent, le reste (accueil, Details...) donne 404
- les deux : tout marche

MapControllerRoute() définit une règle globale ({controller}/{action}/{id?}) que suivent tous les contrôleurs. Depuis ASP.NET Core 3, il enregistre aussi les routes définies par attributs, c'est pour ça que ça marche sans MapControllers(). MapControllers() enregistre seulement les routes définies par attributs, sans aucune règle globale (c'est ce qu'on utilise pour une API). On l'a quand même laissé dans Program.cs pour que ce soit plus clair.

Remarque : quand une action a un attribut de route, elle n'est plus accessible par la route conventionnelle (/Movie/Edit sans id donne 404).

Comparaison :
- Lisibilité : avec les attributs on voit l'URL juste au-dessus de l'action. Avec le routage conventionnel il faut aller voir Program.cs pour savoir quelle URL appelle quelle action.
- Granularité : les attributs permettent une URL différente pour chaque action, plusieurs URLs pour une même action, des contraintes et le verbe HTTP (HttpGet, HttpPost). Le conventionnel applique la même règle partout, et pour un cas particulier il faut ajouter une route en faisant attention à l'ordre.
- Maintenance : avec le conventionnel toutes les routes sont au même endroit, mais si on renomme un contrôleur ou une action l'URL change. Avec les attributs l'URL ne change pas si on renomme, mais les routes sont éparpillées dans tous les contrôleurs.
- API vs vues : les attributs sont plus adaptés à une API REST, le conventionnel suffit pour une application MVC classique avec des vues.

### Question 5

Une vue ne peut avoir qu'un seul @model, et View() ne prend qu'un seul objet. On ne peut donc pas lui passer un Movie et une List<Customer> en même temps.

Le ViewModel règle ce problème : on crée une classe MovieCustomerViewModel qui contient le film et la liste des clients, et on passe cet objet à la vue. La vue reste fortement typée, et on n'a pas besoin de modifier les classes Movie et Customer ni de passer par ViewBag.

## TP2

### Changements notés avec MongoDB

- Schéma : avec SQL Server, les tables et les colonnes sont définies par les entités et les migrations. Avec MongoDB il n'y a pas de schéma : la collection reviews est créée automatiquement au premier ajout et les documents peuvent avoir des champs différents. Par contre, si un document a un champ avec un mauvais type (par exemple "rating": "excellent"), toute la liste des avis n'arrive plus à se charger.
- Migrations : il n'y a pas d'équivalent de dotnet ef migrations ni de table __EFMigrationsHistory. Si on ajoute un champ, les anciens documents ne l'ont pas et c'est au code de gérer ça.
- Transactions : avec EF Core, un SaveChanges est une transaction sur plusieurs tables. MongoDB garantit l'atomicité seulement sur un document. Les transactions sur plusieurs documents demandent un replica set (en local on a eu l'erreur "Standalone servers do not support transactions"). Et on ne peut pas faire une transaction commune entre SQL Server et MongoDB.
- Relations : pas de clé étrangère. Le movieId d'un avis est juste un nombre, donc c'est au contrôleur de vérifier que le film existe, et si on supprime un film ses avis restent.
- Outils : on utilise MongoDB Compass ou mongosh à la place de SSMS.

## TP3

### 2. Clients

#### SQL généré : que remarquez-vous ?

Avec Include :

```sql
SELECT [c].[Id], [c].[Email], [c].[MembershipTypeId], [c].[Name], [m].[Id], [m].[DiscountPercent], [m].[Name]
FROM [rental].[Customers] AS [c]
INNER JOIN [rental].[MembershipTypes] AS [m] ON [c].[MembershipTypeId] = [m].[Id]
ORDER BY [c].[Name]
```

Avec Select vers le ViewModel :

```sql
SELECT [c].[Name], [c].[Email], [m].[Name] AS [MembershipName], [m].[DiscountPercent]
FROM [rental].[Customers] AS [c]
INNER JOIN [rental].[MembershipTypes] AS [m] ON [c].[MembershipTypeId] = [m].[Id]
ORDER BY [c].[Name]
```

Les deux requêtes font la même jointure et le même tri, et l'affichage est le même. La différence c'est que Include récupère toutes les colonnes des deux tables (7 colonnes, avec les Id dont on n'a pas besoin) alors que Select récupère seulement les 4 colonnes affichées. Avec beaucoup de données, Select transfère donc moins de données.

#### Effet de AsNoTracking()

Par défaut EF Core garde en mémoire les entités qu'il lit pour pouvoir détecter les modifications au moment du SaveChanges. Avec AsNoTracking() il ne le fait pas : la requête est plus rapide et utilise moins de mémoire. C'est utile pour une liste qu'on affiche seulement, mais on ne peut plus modifier ces entités puis faire SaveChanges. Avec Select vers un ViewModel ça ne change rien, car un ViewModel n'est pas une entité et EF Core ne le suit pas.

#### Code ModelState : qu'est-ce qu'il produit ?

Ce code récupère toutes les erreurs de tous les champs du formulaire et les met dans une seule liste de messages. La vue affiche cette liste en haut du formulaire.

On y trouve deux types d'erreurs :
- les erreurs de validation, qui viennent des attributs comme [Required] ou [EmailAddress] (par exemple "Le nom est obligatoire.")
- les erreurs de liaison, quand une valeur ne peut pas être convertie, par exemple du texte dans un champ numérique. Ce message est en anglais par défaut ("The value 'abc' is not valid for ...").

Ces messages s'affichent déjà sous chaque champ avec asp-validation-for, donc la liste fait un peu doublon, mais elle permet de voir toutes les erreurs au même endroit.
