using AspCoreCinemaTP4.Data;
using AspCoreCinemaTP4.Models;
using AspCoreCinemaTP4.Repositories;
using AspCoreCinemaTP4.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

// ----- contextes : un par base -----
builder.Services.AddDbContext<CatalogDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("CatalogConnection")));

builder.Services.AddDbContext<RentalDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("RentalConnection")));

builder.Services.AddDbContext<AppIdentityDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("IdentityConnection")));

// ----- Identity -----
builder.Services.AddDefaultIdentity<ApplicationUser>(o => o.SignIn.RequireConfirmedAccount = false)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<AppIdentityDbContext>();

builder.Services.Configure<IdentityOptions>(o =>
{
    o.Password.RequiredLength = 8;
    o.Password.RequireDigit = true;
    o.Password.RequireUppercase = true;
    o.Password.RequireLowercase = true;
    o.Password.RequireNonAlphanumeric = false;
    o.User.RequireUniqueEmail = true;
});

// ----- repositories -----
// pas de AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>)) : il faut dire
// pour chaque entité dans quel contexte elle se trouve (voir Q1)
builder.Services.AddScoped<IGenericRepository<Genre>, GenericRepository<CatalogDbContext, Genre>>();
builder.Services.AddScoped<IGenericRepository<Customer>, GenericRepository<RentalDbContext, Customer>>();
builder.Services.AddScoped<IGenericRepository<MembershipType>, GenericRepository<RentalDbContext, MembershipType>>();
builder.Services.AddScoped<IGenericRepository<Rental>, GenericRepository<RentalDbContext, Rental>>();
builder.Services.AddScoped<IMovieRepository, MovieRepository>();

// MongoDB pour les avis
builder.Services.Configure<MongoSettings>(builder.Configuration.GetSection("MongoDb"));
builder.Services.AddSingleton<IReviewRepository, ReviewRepository>();

// ----- services (scoped comme les DbContext qu'ils utilisent, voir Q5) -----
builder.Services.AddScoped<IMovieService, MovieService>();
builder.Services.AddScoped<IGenreService, GenreService>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IRentalService, RentalService>();
builder.Services.AddScoped<IReviewService, ReviewService>();

var app = builder.Build();

// rôles Admin / Customer et compte admin
using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        await IdentitySeeder.SeedAsync(scope.ServiceProvider, app.Configuration, logger);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Seed Identity impossible : avez-vous fait dotnet ef database update --context AppIdentityDbContext ?");
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// route du TP1 (questions 1 a 3), remplacee par un attribut sur ByRelease a la question 4
// elle doit etre declaree avant la route default
// app.MapControllerRoute(
//     name: "moviesByRelease",
//     pattern: "Movie/released/{year:int:length(4)}/{month:int:range(1,12)?}",
//     defaults: new { controller = "Movie", action = "ByRelease" });

// route conventionnelle pour les actions sans attribut
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// routes par attributs (pas obligatoire ici, MapControllerRoute les prend deja en compte)
app.MapControllers();

// pages Identity (Register, Login, Logout...)
app.MapRazorPages();

app.Run();
