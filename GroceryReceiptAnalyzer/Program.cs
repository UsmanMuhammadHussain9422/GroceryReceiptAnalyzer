using Amazon.BedrockRuntime;
using AutoMapper;
using GroceryReceiptAnalyzer.Data;
using GroceryReceiptAnalyzer.Hubs;
using GroceryReceiptAnalyzer.Services.Implementations;
using GroceryReceiptAnalyzer.Services.Interfaces;
using GroceryReceiptAnalyzer.Utilities;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
//builder.Services.AddSwaggerGen(c =>
//{
//    c.SwaggerDoc("v1", new() { Title = "Grocery Receipt Analyzer API", Version = "v1" });

//    // Include XML comments if available
//    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
//    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
//    if (File.Exists(xmlPath))
//    {
//        c.IncludeXmlComments(xmlPath);
//    }
//});

// Database
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// AutoMapper - Updated approach without deprecated extension
builder.Services.AddSingleton(provider => new MapperConfiguration(cfg =>
{
    cfg.AddProfile<AutoMapperProfile>();
}).CreateMapper());

// HttpClient for LLM services
builder.Services.AddHttpClient<VisionLlmReceiptService>(client =>
{
    client.Timeout = TimeSpan.FromMinutes(2); // LLM calls can take time
});

builder.Services.AddTransient<AmazonBedrockRuntimeClient>();

// Services
builder.Services.AddScoped<IOcrService, VisionLlmReceiptService>();
builder.Services.AddScoped<IReceiptService, ReceiptService>();
builder.Services.AddScoped<IAnalyticsService, AnalyticsService>();

// SignalR
builder.Services.AddSignalR();

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowReactApp", policy =>
    {
        policy.WithOrigins("http://localhost:3000") // React dev servers
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

// Configure file upload limits
builder.Services.Configure<IISServerOptions>(options =>
{
    options.MaxRequestBodySize = 50 * 1024 * 1024; // 50 MB
});

builder.Services.Configure<KestrelServerOptions>(options =>
{
    options.Limits.MaxRequestBodySize = 50 * 1024 * 1024; // 50 MB
});

// Logging
builder.Services.AddLogging(config =>
{
    config.AddConsole();
    config.AddDebug();
});

var app = builder.Build();

// Configure the HTTP request pipeline
//if (app.Environment.IsDevelopment())
//{
//    app.UseSwagger();
//    app.UseSwaggerUI(c =>
//    {
//        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Grocery Receipt Analyzer API V1");
//        c.RoutePrefix = "swagger";
//    });
//}

//app.UseHttpsRedirection();
app.UseStaticFiles(); // For serving uploaded images

app.UseCors("AllowReactApp");

app.UseRouting();
app.UseAuthorization();

app.MapControllers();
app.MapHub<ProcessingHub>("/processingHub");

if (app.Environment.IsDevelopment())
{
    // Ensure database is created and migrations are applied
    await using var scope = app.Services.CreateAsyncScope();
    await using var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await context.Database.EnsureCreatedAsync();
}

// Create uploads directory if it doesn't exist
var uploadsPath = Path.Combine(app.Environment.WebRootPath ?? "wwwroot", "uploads");
Directory.CreateDirectory(uploadsPath);

// Validate LLM configuration on startup
ValidateLlmConfiguration(app.Services, app.Configuration);

app.Run();

static void ValidateLlmConfiguration(IServiceProvider services, IConfiguration configuration)
{
    using var scope = services.CreateScope();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    var provider = configuration["LLM:Provider"];
    logger.LogInformation($"LLM Provider configured: {provider}");

    switch (provider?.ToUpper())
    {
        case "OPENAI":
            var openAiKey = configuration["LLM:OpenAI:ApiKey"];
            if (string.IsNullOrEmpty(openAiKey) || openAiKey == "your-openai-api-key-here")
            {
                logger.LogWarning("OpenAI API key not configured. Set LLM:OpenAI:ApiKey in appsettings.json");
            }
            break;

        case "OLLAMA":
            var ollamaUrl = configuration["LLM:Ollama:BaseUrl"] ?? "http://localhost:11434";
            logger.LogInformation($"Using Ollama at: {ollamaUrl}");
            logger.LogInformation("Make sure Ollama is running with a suitable model (e.g., llama3.1:8b)");
            break;

        default:
            logger.LogWarning($"Unknown LLM provider: {provider}. Defaulting to OpenAI.");
            break;
    }
}
