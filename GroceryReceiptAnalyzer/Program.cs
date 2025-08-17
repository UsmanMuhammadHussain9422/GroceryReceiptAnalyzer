using Amazon;
using Amazon.BedrockRuntime;
using Amazon.BedrockRuntime.Model;
using Amazon.Textract;
using AutoMapper;
using GroceryReceiptAnalyzer.Data;
using GroceryReceiptAnalyzer.Hubs;
using GroceryReceiptAnalyzer.Services.Implementations;
using GroceryReceiptAnalyzer.Services.Interfaces;
using GroceryReceiptAnalyzer.Utilities;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// Database
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// AutoMapper
builder.Services.AddSingleton(provider => new MapperConfiguration(cfg =>
{
    cfg.AddProfile<AutoMapperProfile>();
}).CreateMapper());

// HttpClient for fallback LLM services
builder.Services.AddHttpClient<AmazonBedrockReceiptService>(client =>
{
    client.Timeout = TimeSpan.FromMinutes(2);
});

// Configure AWS clients
var awsRegion = builder.Configuration["AWS:Region"] ?? "us-east-1";
var regionEndpoint = RegionEndpoint.GetBySystemName(awsRegion);

// Amazon Bedrock Runtime Client with proper credential loading
builder.Services.AddSingleton<AmazonBedrockRuntimeClient>(provider =>
{
    var logger = provider.GetRequiredService<ILogger<AmazonBedrockRuntimeClient>>();

    try
    {
        // This will use the AWS credentials chain:
        // 1. Environment variables
        // 2. AWS credentials file (~/.aws/credentials) 
        // 3. IAM roles (if on AWS)
        var config = new AmazonBedrockRuntimeConfig
        {
            RegionEndpoint = regionEndpoint,
            Timeout = TimeSpan.FromMinutes(2),
            MaxErrorRetry = 3
        };

        var client = new AmazonBedrockRuntimeClient(config);
        logger.LogInformation("Bedrock client created successfully with default credential provider");
        return client;
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Failed to create Bedrock client");
        throw;
    }
});

// Amazon Textract Client with proper credential loading
builder.Services.AddSingleton<AmazonTextractClient?>(provider =>
{
    var useTextract = builder.Configuration.GetValue<bool>("AWS:UseTextract", false);
    var logger = provider.GetRequiredService<ILogger<AmazonTextractClient>>();

    if (!useTextract)
    {
        logger.LogInformation("Textract disabled");
        return null;
    }

    try
    {
        var config = new AmazonTextractConfig
        {
            RegionEndpoint = regionEndpoint,
            Timeout = TimeSpan.FromMinutes(1),
            MaxErrorRetry = 2
        };

        var client = new AmazonTextractClient(config);
        logger.LogInformation("Textract client created successfully");
        return client;
    }
    catch (Exception ex)
    {
        logger.LogWarning(ex, "Failed to create Textract client");
        return null;
    }
});

// Services - Use Amazon-specific service
builder.Services.AddScoped<IOcrService, AmazonBedrockReceiptService>();
builder.Services.AddScoped<IReceiptService, ReceiptService>();
builder.Services.AddScoped<IAnalyticsService, AnalyticsService>();

// SignalR
builder.Services.AddSignalR();

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowReactApp", policy =>
    {
        policy.WithOrigins("http://localhost:3000", "http://localhost:3001")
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
    config.SetMinimumLevel(LogLevel.Information);
});

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}

app.UseStaticFiles(); // For serving uploaded images
app.UseCors("AllowReactApp");
app.UseRouting();
app.UseAuthorization();

app.MapControllers();
app.MapHub<ProcessingHub>("/processingHub");

// Database initialization
if (app.Environment.IsDevelopment())
{
    await using var scope = app.Services.CreateAsyncScope();
    await using var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await context.Database.EnsureCreatedAsync();
}

// Create uploads directory
var uploadsPath = Path.Combine(app.Environment.WebRootPath ?? "wwwroot", "uploads");
Directory.CreateDirectory(uploadsPath);

// Validate AWS and model configuration
await ValidateAwsConfiguration(app.Services, app.Configuration);

app.Run();

static async Task ValidateAwsConfiguration(IServiceProvider services, IConfiguration configuration)
{
    using var scope = services.CreateScope();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    try
    {
        var region = configuration["AWS:Region"] ?? "eu-central-1";
        var model = configuration["LLM:Bedrock:Model"] ?? "amazon.nova-pro-v1:0";
        var useTextract = configuration.GetValue<bool>("AWS:UseTextract", true);

        logger.LogInformation("=== AWS Configuration ===");
        logger.LogInformation($"AWS Region: {region}");
        logger.LogInformation($"Bedrock Model: {model}");
        logger.LogInformation($"Textract Enabled: {useTextract}");

        // Test Bedrock connection
        var bedrockClient = scope.ServiceProvider.GetRequiredService<AmazonBedrockRuntimeClient>();

        logger.LogInformation("✓ Bedrock client initialized successfully");

        // Test Textract connection if enabled
        var textractClient = scope.ServiceProvider.GetService<AmazonTextractClient>();
        if (textractClient != null)
        {
            logger.LogInformation("✓ Textract client initialized successfully");
        }
        else
        {
            logger.LogInformation("⚠ Textract client not available - only vision models supported");
        }

        // Validate model selection
        if (model.Contains("nova"))
        {
            logger.LogInformation("✓ Using Amazon Nova (vision-capable model)");
            logger.LogInformation("  Supported: Direct image processing");
        }
        else if (model.Contains("titan"))
        {
            if (textractClient != null)
            {
                logger.LogInformation("✓ Using Amazon Titan with Textract OCR");
                logger.LogInformation("  Supported: Text processing with OCR preprocessing");
            }
            else
            {
                logger.LogError("❌ Amazon Titan requires Textract for image processing");
                logger.LogError("   Enable Textract or switch to Amazon Nova model");
            }
        }

        // Provide recommendations
        logger.LogInformation("\n=== Recommendations ===");
        if (model.Contains("nova"))
        {
            logger.LogInformation("✓ Optimal configuration for receipt processing");
        }
        else
        {
            logger.LogInformation("💡 Consider using amazon.nova-pro-v1:0 for best receipt processing performance");
        }

        // Test basic connectivity with a simple request (optional)
        if (configuration.GetValue<bool>("AWS:TestConnection", false))
        {
            await TestBedrockConnection(bedrockClient, model, logger);
        }

        logger.LogInformation("=== Configuration Complete ===\n");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "❌ AWS Configuration Error");
        logger.LogError("Please check:");
        logger.LogError("  1. AWS credentials are configured");
        logger.LogError("  2. IAM permissions for Bedrock and Textract");
        logger.LogError("  3. Models are enabled in Bedrock console");
        logger.LogError("  4. Region is correct");

        // Don't stop the application, but warn about potential issues
        logger.LogWarning("Application starting with AWS configuration issues - receipt processing may fail");
    }
}

static async Task TestBedrockConnection(AmazonBedrockRuntimeClient client, string model, ILogger logger)
{
    try
    {
        logger.LogInformation("Testing Bedrock connection...");

        var testRequest = new
        {
            messages = new[]
            {
                new
                {
                    role = "user",
                    content = new object[]
                    {
                        new { text = "Respond with: Connection test successful" }
                    }
                }
            },
            inferenceConfig = new
            {
                max_new_tokens = 50,
                temperature = 0.1
            }
        };

        var requestBody = System.Text.Json.JsonSerializer.Serialize(testRequest);
        var request = new InvokeModelRequest
        {
            ModelId = model,
            Body = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(requestBody)),
            ContentType = "application/json"
        };

        var response = await client.InvokeModelAsync(request);

        using var reader = new StreamReader(response.Body);
        var responseContent = await reader.ReadToEndAsync();

        logger.LogInformation("✓ Bedrock connection test successful");
        logger.LogDebug($"Test response: {responseContent}");
    }
    catch (Exception ex)
    {
        logger.LogWarning(ex, "⚠ Bedrock connection test failed - but this might be normal if model access isn't fully configured");
    }
}