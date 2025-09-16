using Microsoft.AspNetCore.Http;

namespace CustomerService.Application.Interfaces;

public interface IFileMetadataService
{
    (string Format, long Size) Extract(IFormFile file);
}