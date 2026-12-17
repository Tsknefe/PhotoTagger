using Microsoft.EntityFrameworkCore;
using PhotoTagger.Data;
using Microsoft.OpenApi.Models;
using System.Text.Json.Serialization;
using Azure;
using Azure.AI.Vision.ImageAnalysis;

var builder = WebApplication.CreateBuilder(args);

// DB
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

// Azure Vision client
builder.Services.AddSingleton(sp =>
{
    var cfg = sp.GetRequiredService<IConfiguration>();
    var endpoint = cfg["Vision:Endpoint"];
    var key = cfg["Vision:Key"];
    return new ImageAnalysisClient(new Uri(endpoint), new AzureKeyCredential(key));
});

// Controllers (JSON döngüleri vs.)
builder.Services.AddControllers()
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
        o.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    });

// Swagger + IFormFile binary map
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>//özelleþtirilmiþ
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "PhotoTagger API", Version = "v1" });

    // IFormFile'ý binary olarak tanýt
    c.MapType<IFormFile>(() => new OpenApiSchema { Type = "string", Format = "binary" });
});


var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var feature = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>();
        context.Response.StatusCode = 500;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new { error = feature?.Error.Message });
    });
});

// app.UseHttpsRedirection();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthorization();
app.MapControllers();
if (!app.Environment.IsDevelopment())
{
    app.MapFallbackToFile("/index.html");

}

app.Run();
