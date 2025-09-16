using CustomerService.Application.Interfaces;
using CustomerService.Application.Mappings;
using CustomerService.Application.Services;
using CustomerService.Core.Interfaces;
using CustomerService.Infrastructure;
using CustomerService.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using HealthChecks.UI.Client;
using StackExchange.Redis;
using RabbitMQ.Client;

var builder = WebApplication.CreateBuilder(args);


Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("logs/customer-service-.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();

builder.Host.UseSerilog();


builder.Services.AddDbContext<CustomerDbContext>(options =>
{
    var cs = builder.Configuration.GetConnectionString("Oracle");
    options.UseOracle(cs);
});

builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
builder.Services.AddScoped<ICustomerService, CustomerService.Application.Services.CustomerService>();

builder.Services.AddAutoMapper(typeof(CustomerProfile).Assembly);
builder.Services.AddScoped<IFileUploadService, FileUploadService>();
builder.Services.AddScoped<IFileMetadataService, FileMetadataService>();
builder.Services.AddScoped<ICacheService, CacheService>();


builder.Services.AddSingleton<IConnectionFactory>(sp =>
{
    var configuration = builder.Configuration;
    return new ConnectionFactory
    {
        HostName = configuration["RabbitMQ:Host"],
        UserName = configuration["RabbitMQ:User"],
        Password = configuration["RabbitMQ:Password"]
    };
});

builder.Services.AddSingleton<IConnection>(sp =>
{
    var factory = sp.GetRequiredService<IConnectionFactory>();
    return factory.CreateConnection();
});


builder.Services.AddHostedService<EventConsumerService>();


builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
{
    var connectionString = builder.Configuration.GetConnectionString("Redis");
    return ConnectionMultiplexer.Connect(connectionString);
});


builder.Services.AddHealthChecks()
    .AddOracle(builder.Configuration.GetConnectionString("Oracle"))
    .AddRedis(builder.Configuration.GetConnectionString("Redis"));

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddMemoryCache();

var app = builder.Build();


app.UseSerilogRequestLogging();

app.UseStaticFiles();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthorization();


app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready"),
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false,
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});

app.MapControllers();

try
{
    Log.Information("Starting Customer Service");
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Customer Service terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}