using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;
using System.Globalization;
using WebApplication1.Models;
using WebApplication1.Services;
//using WebApplication1.Services.WebApplication1.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.SetMinimumLevel(LogLevel.Information);
// ============ CONFIGURATION API LLM ============

// ============ CONFIGURATION DE LA CULTURE ============
var cultureInfo = new CultureInfo("fr-FR");
cultureInfo.NumberFormat.NumberDecimalSeparator = ".";
cultureInfo.NumberFormat.CurrencyDecimalSeparator = ".";
CultureInfo.DefaultThreadCurrentCulture = cultureInfo;
CultureInfo.DefaultThreadCurrentUICulture = cultureInfo;

builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    options.DefaultRequestCulture = new Microsoft.AspNetCore.Localization.RequestCulture(cultureInfo);
    options.SupportedCultures = new List<CultureInfo> { cultureInfo };
    options.SupportedUICultures = new List<CultureInfo> { cultureInfo };
});

builder.Services.AddScoped<IProductSearchService, ProductSearchService>();

// ============ CONFIGURATION REDIS ============
var redisConnectionString = builder.Configuration["Redis:Configuration"] ?? "localhost:6379";
var configOptions = new ConfigurationOptions
{
    EndPoints = { redisConnectionString },
    AbortOnConnectFail = false,
    ConnectTimeout = 5000,
    SyncTimeout = 5000
};

if (redisConnectionString.StartsWith("redis://"))
{
    var redisUri = new Uri(redisConnectionString);
    configOptions.EndPoints.Clear();
    configOptions.EndPoints.Add($"{redisUri.Host}:{redisUri.Port}");

    if (!string.IsNullOrEmpty(redisUri.UserInfo))
    {
        var password = redisUri.UserInfo.Split(':')[1];
        configOptions.Password = password;
    }

    configOptions.Ssl = false;
}

try
{
    var redis = ConnectionMultiplexer.Connect(configOptions);
    builder.Services.AddSingleton<IConnectionMultiplexer>(redis);
    Console.WriteLine("✅ Connecté à Redis avec succès");
}
catch (Exception ex)
{
    Console.WriteLine($"❌ Erreur de connexion Redis: {ex.Message}");
    throw;
}

// ============ AJOUT DES SERVICES ============
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();
builder.Services.AddLogging();
builder.Services.AddHttpClient();

// Services
builder.Services.AddScoped<CartService>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IChatbotService, ChatbotService>();
builder.Services.AddMemoryCache();


builder.Services.AddScoped<IRAGService, RAGService>();

// IMPORTANT: Assurez-vous que les contrôleurs sont chargés
builder.Services.AddControllers()
    .AddApplicationPart(typeof(Program).Assembly);

// Base de données
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// JSON configuration
builder.Services.AddControllersWithViews()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = null;
        options.JsonSerializerOptions.WriteIndented = true;
    });
builder.Services.AddMemoryCache();

builder.Services.AddHttpClient<IGoogleAIService, GoogleAIService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
    client.DefaultRequestHeaders.Add("User-Agent", "WebApplication1-ChatBot/1.0");
});

// ============ SERVICES CHATBOT ============
// Ajoutez ces modèles dans votre projet

// 1. Créez d'abord ces classes dans votre projet :

// Models/Chat/GoogleAIOptions.cs
/*
public class GoogleAIOptions
{
    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = "gemini-pro";
}
*/

// 2. Puis configurez le service
builder.Services.AddMemoryCache();
// builder.Services.AddScoped<IChatbotService, ChatbotService>(); // Décommentez quand vous aurez créé la classe

// Configuration Google AI
// builder.Services.Configure<GoogleAIOptions>(
//     builder.Configuration.GetSection("GoogleAI")); // Décommentez quand vous aurez créé la classe

// Si vous utilisez Session pour maintenir la conversation
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// ============ CONSTRUCTION DE L'APPLICATION ============
var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}

// Middleware
app.UseRequestLocalization();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

// IMPORTANT: Middleware de session doit être avant MapControllerRoute
app.UseSession();

// ============ ROUTES API ============

// Route de test simple
app.MapGet("/api/test", () => new
{
    message = "API .NET fonctionne",
    timestamp = DateTime.Now,
    llmApi = "http://localhost:8000",
    status = "active"
});



// ============ CONFIGURATION DES ROUTES MVC ============
// Routes pour les Pages Razor
app.MapRazorPages();

// Routes pour les Contrôleurs MVC
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "products",
    pattern: "Products/{action=Index}/{id?}",
    defaults: new { controller = "Products" });
app.MapControllerRoute(
    name: "chat-api",
    pattern: "api/chat/{action}",
    defaults: new { controller = "Chat" });

// Route pour RAG
app.MapControllerRoute(
    name: "ragapi",
    pattern: "api/rag/{action}",
    defaults: new { controller = "RAG" });

// ============ INITIALISATION DES DONNÉES ============
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<AppDbContext>();
        context.Database.EnsureCreated();
        SeedData.Initialize(services);
        Console.WriteLine("✅ Base de données initialisée avec succès");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"❌ Erreur lors de l'initialisation: {ex.Message}");
    }
}
using var ragScope = app.Services.CreateScope();
var ragService = ragScope.ServiceProvider.GetRequiredService<IRAGService>();
await ragService.InitializeKnowledgeBaseAsync(Path.Combine(app.Environment.ContentRootPath, "DocRAG"));


app.Run();