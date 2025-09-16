using Microsoft.EntityFrameworkCore;
using FluentValidation;
using RabbitMQ.Client;
using StackExchange.Redis;
using TransactionService.Infrastructure;
using TransactionService.Infrastructure.Repositories;
using TransactionService.Application.Interfaces;
using TransactionService.Application.Mappings;
using TransactionService.Application.Validations;
using TransactionService.Core.Interfaces;

var builder = WebApplication.CreateBuilder(args);

var configuration = builder.Configuration;

builder.Services.AddDbContext<TransactionDbContext>(options =>
{
    options.UseOracle("ConnectionStrings");
});


builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddScoped<ITransactionRepository, TransactionRepository>();
builder.Services.AddScoped<ITransactionService, TransactionService.Application.Services.TransactionService>();

builder.Services.AddAutoMapper(typeof(TransactionProfile).Assembly);

builder.Services.AddValidatorsFromAssemblyContaining<CreateTransactionDtoValidator>();

builder.Services.AddSingleton<IConnectionFactory>(_ => new ConnectionFactory
{
    HostName = configuration["RabbitMQ:Host"],
    UserName = configuration["RabbitMQ:User"],
    Password = configuration["RabbitMQ:Password"]
});

builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
    ConnectionMultiplexer.Connect(configuration["Redis:ConnectionString"]!));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseStaticFiles(); 
app.UseHttpsRedirection();
app.UseRouting();     
app.UseAuthorization();
app.MapControllers();

app.Run();
