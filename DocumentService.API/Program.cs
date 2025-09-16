using DocumentService.Application.Interfaces;
using DocumentService.Core.Interfaces;
using DocumentService.Infrastructure;
using DocumentService.Infrastructure.FileStorage;
using DocumentService.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;



var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.Configure<FileStorageOptions>(options =>
{
    options.RootPath = Path.Combine(builder.Environment.WebRootPath);
});
builder.Services.AddScoped<IFileStorageProvider, LocalFileStorageProvider>();

builder.Services.AddDbContext<DocumentDbContext>(options =>
{
    var cs = builder.Configuration.GetConnectionString("Oracle");
    options.UseOracle(cs);
});

builder.Services.AddScoped<IDocumentRepository, DocumentRepository>();
builder.Services.AddScoped<IDocumentService, DocumentService.Application.Services.DocumentService>();

builder.Services.AddControllers();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();