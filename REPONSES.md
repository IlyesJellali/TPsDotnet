# Réponses TP3

## 2. Clients

### SQL généré : que remarquez-vous ?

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

### Effet de AsNoTracking()

Par défaut EF Core garde en mémoire les entités qu'il lit pour pouvoir détecter les modifications au moment du SaveChanges. Avec AsNoTracking() il ne le fait pas : la requête est plus rapide et utilise moins de mémoire. C'est utile pour une liste qu'on affiche seulement, mais on ne peut plus modifier ces entités puis faire SaveChanges. Avec Select vers un ViewModel ça ne change rien, car un ViewModel n'est pas une entité et EF Core ne le suit pas.

### Code ModelState : qu'est-ce qu'il produit ?

Ce code récupère toutes les erreurs de tous les champs du formulaire et les met dans une seule liste de messages. La vue affiche cette liste en haut du formulaire.

On y trouve deux types d'erreurs :
- les erreurs de validation, qui viennent des attributs comme [Required] ou [EmailAddress] (par exemple "Le nom est obligatoire.")
- les erreurs de liaison, quand une valeur ne peut pas être convertie, par exemple du texte dans un champ numérique. Ce message est en anglais par défaut ("The value 'abc' is not valid for ...").

Ces messages s'affichent déjà sous chaque champ avec asp-validation-for, donc la liste fait un peu doublon, mais elle permet de voir toutes les erreurs au même endroit.
