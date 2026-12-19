using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Azure;
using Azure.AI.Vision.ImageAnalysis;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using PhotoTagger.Data;
using PhotoTagger.Middleware;
using PhotoTagger.Services.Photos;
using PhotoTagger.Services.Storage;
using PhotoTagger.Services.Taggers;

var builder = WebApplication.CreateBuilder(args);

// DB
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

// Azure Vision client
builder.Services.AddSingleton(sp =>
{
    var cfg = sp.GetRequiredService<IConfiguration>();
    var endpoint = cfg["Vision:Endpoint"] ?? throw new InvalidOperationException("Vision:Endpoint tanımlı değil.");
    var key = cfg["Vision:Key"] ?? throw new InvalidOperationException("Vision:Key tanımlı değil.");
    return new ImageAnalysisClient(new Uri(endpoint), new AzureKeyCredential(key));
});

// Uygulama servisleri
builder.Services.AddSingleton<IStorageService, LocalStorageService>();
builder.Services.AddSingleton<ITagger, AzureVisionTagger>();
builder.Services.AddScoped<IPhotoService, PhotoService>();

// Global hata yönetimi (RFC 7807 ProblemDetails)
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Rate Limiting (Azure Vision maliyet koruması)
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("upload-policy", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

// Controllers
builder.Services.AddControllers()
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
        o.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    });

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "PhotoTagger API", Version = "v1" });
    c.MapType<IFormFile>(() => new OpenApiSchema { Type = "string", Format = "binary" });
});

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRateLimiter();
app.UseAuthorization();
app.MapControllers();

if (!app.Environment.IsDevelopment())
{
    app.MapFallbackToFile("/index.html");
}

app.Run();