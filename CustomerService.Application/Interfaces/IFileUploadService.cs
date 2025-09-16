using Microsoft.AspNetCore.Http;

namespace CustomerService.Application.Interfaces;

public interface IFileUploadService
{
    Task<(string Url, string FileName, string ContentType, long Size)> SaveCustomerPhotoAsync(IFormFile file);
    Task DeleteAsync(string fileName);
}
