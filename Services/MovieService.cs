using AspCoreCinemaTP4.Models;
using AspCoreCinemaTP4.Repositories;
using AspCoreCinemaTP4.ViewModels;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;

namespace AspCoreCinemaTP4.Services
{
    public class MovieService : IMovieService
    {
        private readonly IMovieRepository _movies;
        private readonly IGenericRepository<Genre> _genres;
        private readonly IReviewRepository _reviews;

        public MovieService(IMovieRepository movies, IGenericRepository<Genre> genres, IReviewRepository reviews)
        {
            _movies = movies;
            _genres = genres;
            _reviews = reviews;
        }

        // ----- CRUD -----

        public async Task<MovieIndexViewModel> GetIndexPageAsync(string? sortOrder, int page, int pageSize)
        {
            IQueryable<Movie> query = _movies.Query().Include(m => m.Genre);
            var vm = new MovieIndexViewModel();
            await FillPageAsync(vm, query, sortOrder, page, pageSize);
            return vm;
        }

        // le film vient de SQL Server, les avis et la moyenne de MongoDB
        public async Task<MovieDetailsViewModel?> GetDetailsAsync(int id)
        {
            var movie = await _movies.GetWithGenreAsync(id);
            if (movie is null) return null;

            var vm = new MovieDetailsViewModel { Movie = movie };
            try
            {
                vm.Reviews = await _reviews.GetByMovieAsync(id);
                var summary = await _reviews.GetSummaryAsync(id);
                vm.AverageRating = summary.Average;
                vm.ReviewCount = summary.Count;
            }
            catch (Exception ex) when (ex is MongoException or TimeoutException)
            {
                vm.ReviewsError = "Les avis sont indisponibles (MongoDB injoignable).";
            }
            catch (FormatException)
            {
                // si un avis a un champ avec un mauvais type, toute la liste plante
                vm.ReviewsError = "Les avis sont illisibles : un document de la collection a un format inattendu.";
            }
            return vm;
        }

        public Task<Movie?> GetByIdAsync(int id) => _movies.Query().FirstOrDefaultAsync(m => m.Id == id);

        public Task<Movie?> GetWithGenreAsync(int id) => _movies.GetWithGenreAsync(id);

        public Task<bool> GenreExistsAsync(Guid genreId) => _genres.Query().AnyAsync(g => g.Id == genreId);

        public async Task CreateAsync(Movie movie)
        {
            movie.IsAvailable = true; // pas saisi par l'utilisateur
            await _movies.AddAsync(movie);
            await _movies.SaveChangesAsync();
        }

        public async Task<bool> UpdateAsync(int id, string name, Guid genreId)
        {
            // on recharge le film et on change seulement le nom et le genre
            var movie = await _movies.GetByIdAsync(id);
            if (movie is null) return false;

            movie.Name = name;
            movie.GenreId = genreId;
            await _movies.SaveChangesAsync();
            return true;
        }

        public async Task<ServiceResult> DeleteAsync(int id)
        {
            var movie = await _movies.GetByIdAsync(id);
            if (movie is null) return ServiceResult.Fail("Ce film n'existe pas.");

            // pas de clé étrangère avec la base des locations, donc on vérifie ici qu'il n'est pas loué
            if (!movie.IsAvailable)
                return ServiceResult.Fail($"Impossible de supprimer « {movie.Name} » : le film est actuellement loué.");

            _movies.Remove(movie);
            await _movies.SaveChangesAsync();
            return ServiceResult.Ok();
        }

        // ----- I.4 -----

        // 1. films du genre choisi par l'utilisateur (LINQ écrit ici avec Query())
        public Task<List<Movie>> GetMoviesOfGenreAsync(Guid genreId) =>
            _movies.Query()
                .Include(m => m.Genre)
                .Where(m => m.GenreId == genreId)
                .OrderBy(m => m.Name)
                .ToListAsync();

        // 2. tous les films par nom puis par genre
        public Task<List<Movie>> GetAllSortedAsync() =>
            _movies.Query()
                .Include(m => m.Genre)
                .OrderBy(m => m.Name)
                .ThenBy(m => m.Genre!.Name)
                .ToListAsync();

        // 3. films par GenreId en passant par la méthode du repository spécifique
        public Task<List<Movie>> GetByGenreIdAsync(Guid genreId) => _movies.GetByGenreAsync(genreId);

        // 4. films disponibles d'un genre, avec tri et pagination (tout est fait par SQL Server)
        public async Task<AvailableMoviesViewModel> GetAvailableByGenreAsync(Guid genreId, string? sortOrder, int page, int pageSize)
        {
            IQueryable<Movie> query = _movies.Query()
                .Include(m => m.Genre)
                .Where(m => m.IsAvailable && m.GenreId == genreId);

            var vm = new AvailableMoviesViewModel { GenreId = genreId };
            vm.Sql = await FillPageAsync(vm, query, sortOrder, page, pageSize);
            return vm;
        }

        // 4 bis. même chose mais avec ToList() trop tôt (version à ne pas faire, pour comparer le SQL)
        public async Task<AvailableMoviesViewModel> GetAvailableByGenreToListTropTotAsync(Guid genreId, string? sortOrder, int page, int pageSize)
        {
            var query = _movies.Query().Include(m => m.Genre);
            var vm = new AvailableMoviesViewModel { GenreId = genreId, SqlToListTropTot = query.ToQueryString() };

            // la requête part ici : tous les films arrivent en mémoire
            var allMovies = await query.ToListAsync();

            // filtre, tri et pagination faits en C# (LINQ to Objects) et plus par SQL Server
            var filtered = allMovies.Where(m => m.IsAvailable && m.GenreId == genreId).AsQueryable();
            var (sorted, normalized) = ApplySort(filtered, sortOrder);

            pageSize = Math.Clamp(pageSize, 1, 50);
            vm.PageSize = pageSize;
            vm.SortOrder = normalized;
            vm.TotalCount = sorted.Count();
            vm.Page = Math.Clamp(page, 1, vm.TotalPages);
            vm.Movies = sorted.Skip((vm.Page - 1) * pageSize).Take(pageSize).ToList();
            return vm;
        }

        // ----- I.5 -----

        // 5. projection : on ne renvoie que ce que la vue affiche
        public Task<List<MovieListItemVm>> GetMovieListAsync() =>
            _movies.Query()
                .OrderBy(m => m.Name)
                .Select(m => new MovieListItemVm
                {
                    Name = m.Name,
                    GenreName = m.Genre!.Name,
                    IsAvailable = m.IsAvailable
                })
                .ToListAsync();

        // 6. nombre de films par genre, y compris les genres sans film
        public async Task<List<GenreCountVm>> GetMovieCountByGenreAsync()
        {
            // le GroupBy ne voit que les genres qui ont des films...
            var counts = await _movies.Query()
                .GroupBy(m => m.GenreId)
                .Select(g => new { GenreId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.GenreId, x => x.Count);

            // ...donc on repart de la liste des genres et on met 0 pour ceux qui manquent
            var genres = await _genres.Query().ToListAsync();

            return genres
                .Select(g => new GenreCountVm
                {
                    GenreId = g.Id,
                    GenreName = g.Name,
                    MovieCount = counts.GetValueOrDefault(g.Id)
                })
                .OrderByDescending(x => x.MovieCount)
                .ThenBy(x => x.GenreName)
                .ToList();
        }

        // 7. filtres optionnels ajoutés un par un sur le IQueryable
        public Task<List<Movie>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable)
        {
            IQueryable<Movie> query = _movies.Query().Include(m => m.Genre);

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var k = keyword.Trim().ToLower();
                query = query.Where(m => m.Name.ToLower().Contains(k));
            }

            if (genreId.HasValue)
                query = query.Where(m => m.GenreId == genreId.Value);

            if (onlyAvailable)
                query = query.Where(m => m.IsAvailable);

            return query.OrderBy(m => m.Name).ToListAsync();
        }

        // ----- méthodes privées -----

        // tri + pagination communs à la liste des films et à la requête 4, renvoie le SQL de la page
        private static async Task<string> FillPageAsync(MovieIndexViewModel vm, IQueryable<Movie> query,
            string? sortOrder, int page, int pageSize)
        {
            var (sorted, normalized) = ApplySort(query, sortOrder);

            pageSize = Math.Clamp(pageSize, 1, 50);
            vm.PageSize = pageSize;
            vm.SortOrder = normalized;
            vm.TotalCount = await sorted.CountAsync();
            vm.Page = Math.Clamp(page, 1, vm.TotalPages);

            var pageQuery = sorted.Skip((vm.Page - 1) * pageSize).Take(pageSize);
            vm.Movies = await pageQuery.ToListAsync();
            return pageQuery.ToQueryString();
        }

        // ThenBy(Id) pour avoir toujours le même ordre (sinon la pagination peut sauter des films)
        private static (IQueryable<Movie> Query, string SortOrder) ApplySort(IQueryable<Movie> query, string? sortOrder) =>
            sortOrder switch
            {
                "id"             => (query.OrderBy(m => m.Id), "id"),
                "id_desc"        => (query.OrderByDescending(m => m.Id), "id_desc"),
                "name_desc"      => (query.OrderByDescending(m => m.Name).ThenBy(m => m.Id), "name_desc"),
                "genre"          => (query.OrderBy(m => m.Genre!.Name).ThenBy(m => m.Name).ThenBy(m => m.Id), "genre"),
                "genre_desc"     => (query.OrderByDescending(m => m.Genre!.Name).ThenBy(m => m.Name).ThenBy(m => m.Id), "genre_desc"),
                "available"      => (query.OrderBy(m => m.IsAvailable).ThenBy(m => m.Name).ThenBy(m => m.Id), "available"),
                "available_desc" => (query.OrderByDescending(m => m.IsAvailable).ThenBy(m => m.Name).ThenBy(m => m.Id), "available_desc"),
                _                => (query.OrderBy(m => m.Name).ThenBy(m => m.Id), "name"),
            };
    }
}
