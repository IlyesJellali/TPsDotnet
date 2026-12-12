using AspCoreCinemaTP123.Data;
using AspCoreCinemaTP123.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// contexte du catalogue
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// 2e contexte pour les locations (autre base)
builder.Services.AddDbContext<RentalDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection2")));

// MongoDB pour les avis
builder.Services.Configure<MongoSettings>(builder.Configuration.GetSection("MongoDb"));
builder.Services.AddSingleton<ReviewService>();

// service de location, en scoped comme les DbContext qu'il utilise
builder.Services.AddScoped<RentalService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}
app.UseRouting();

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

app.Run();
