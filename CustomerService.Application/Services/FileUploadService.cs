using CustomerService.Application.Interfaces;
using Microsoft.AspNetCore.Http;

namespace CustomerService.Application.Services;
public class FileUploadService : IFileUploadService
{
    private readonly string _uploadPath;

    public FileUploadService()
    {
        _uploadPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "customer");
        if (!Directory.Exists(_uploadPath))
        {
            Directory.CreateDirectory(_uploadPath);
        }
    }

    public async Task<(string Url, string FileName, string ContentType, long Size)> SaveCustomerPhotoAsync(IFormFile file)
    {
        var fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
        var filePath = Path.Combine(_uploadPath, fileName);

        await using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        var relativeUrl = $"/images/customer/{fileName}";

        return (relativeUrl, fileName, file.ContentType, file.Length);
    }

    public Task DeleteAsync(string fileName)
    {
        var filePath = Path.Combine(_uploadPath, fileName);
        if (File.Exists(filePath))
        {
            File.Delete(filePath);
        }
        return Task.CompletedTask;
    }
}