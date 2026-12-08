using Biblioteca.Data;
using Biblioteca.Models;
using Biblioteca.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.ML;
using Microsoft.ML;

var builder = WebApplication.CreateBuilder(args);

var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? builder.Configuration.GetConnectionString("BibliotecaContext")
    ?? builder.Configuration.GetConnectionString("LibraryContext")
    ?? builder.Configuration.GetValue<string>("ConnectionStrings:DefaultConnection")
    ?? "Server=(localdb)\\mssqllocaldb;Database=BibliotecaDb;Trusted_Connection=True;MultipleActiveResultSets=true";

builder.Services.AddDbContext<BibliotecaContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddDbContext<LibraryContext>(options =>
    options.UseSqlServer(connectionString));

// ML.NET PredictionEnginePool regisztrálása (ha van .mlnet fájl, betölti; ha nincs, üres dummy modellt ad, hogy ne legyen null)
var modelPath =
    builder.Configuration["MLModelPath"]
    ?? Directory.GetFiles(AppContext.BaseDirectory, "*.mlnet", SearchOption.AllDirectories).FirstOrDefault()
    ?? Directory.GetFiles(Directory.GetCurrentDirectory(), "*.mlnet", SearchOption.AllDirectories).FirstOrDefault();

if (!string.IsNullOrWhiteSpace(modelPath) && File.Exists(modelPath))
{
    builder.Services.AddPredictionEnginePool<BookRating, BookRatingPrediction>()
        .FromFile(filePath: modelPath, watchForChanges: true);
}
else
{
    var mlContext = new MLContext();
    var emptyData = mlContext.Data.LoadFromEnumerable(Array.Empty<BookRating>());
    var dummyModel = mlContext.Transforms.CopyColumns("Score", "Label").Fit(emptyData);
    builder.Services.AddSingleton<PredictionEnginePool<BookRating, BookRatingPrediction>>(_ => null!);
    builder.Services.AddSingleton(dummyModel);
}

builder.Services.AddScoped<RecommendationService>();
builder.Services.AddRazorPages();
builder.Services.AddControllersWithViews();
builder.Services.AddGrpc();
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();

var app = builder.Build();
app.MapMcp("/mcp");

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapGrpcService<RecommenderGrpcService>();
app.MapRazorPages();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();