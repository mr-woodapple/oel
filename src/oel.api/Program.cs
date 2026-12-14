using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using Oel.Api.Binding;
using Oel.Api.Context;
using Oel.Api.Services;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddProblemDetails();
builder.Services.AddSingleton<PhotoProcessor>();
builder.Services.AddScoped<PhotoStore>();
builder.Services.AddScoped<PhotoCleanup>();
builder.Services.AddHostedService<PhotoCleanupWorker>();
builder.Services.AddHostedService<LegacyPhotoWorker>();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("photo-upload", _ => RateLimitPartition.GetConcurrencyLimiter("photo-upload",
        _ => new ConcurrencyLimiterOptions { PermitLimit = 2, QueueLimit = 0 }));
});

builder.Services.AddHttpClient<GeoapifyService>(client =>
{
    client.BaseAddress = new Uri("https://api.geoapify.com/");
    client.Timeout = TimeSpan.FromSeconds(15);
}).RemoveAllLoggers(); // Geoapify URLs contain the API key and location queries.

// Add services to the container.
builder.Services.AddControllers(options =>
{
    var formValueProviderIndex = options.ValueProviderFactories
        .Select((factory, index) => (factory, index))
        .Single(item => item.factory is FormValueProviderFactory)
        .index;

    options.ValueProviderFactories[formValueProviderIndex] =
        new InvariantCultureFormValueProviderFactory();
});

// Configure database connection
builder.Services.AddDbContext<OelContext>(
    options => options.UseSqlServer(builder.Configuration.GetConnectionString("DatabaseConnection")));

// Configuring CORS (only for local development)
#if DEBUG
builder.Services.AddCors(options =>
{
    options.AddPolicy("OelFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:5173")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});
#endif

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

WebApplication app = builder.Build();
app.UseExceptionHandler();
app.UseRateLimiter();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseCors("OelFrontend");
}

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGroup("/api").MapControllers();
app.MapFallback("/api/{**path}", () => Results.NotFound());
app.MapFallbackToFile("index.html");

// Apply migrations automatically on startup, but do not contact the database while EF tooling inspects the model.
if (!EF.IsDesignTime)
{
    using IServiceScope scope = app.Services.CreateScope();
    Console.WriteLine("Applying migrations...");
    var db = scope.ServiceProvider.GetRequiredService<OelContext>();
    db.Database.Migrate();
}

app.Run();
