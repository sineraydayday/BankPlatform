using CustomerService.Application.Interfaces;
using Microsoft.AspNetCore.Http;

namespace CustomerService.Application.Services;

public class FileMetadataService : IFileMetadataService
{
    public (string Format, long Size) Extract(IFormFile file)
    {
        if (file == null)
            throw new ArgumentNullException(nameof(file));

        var format = Path.GetExtension(file.FileName).TrimStart('.').ToUpperInvariant();

        var size = file.Length;

        return (format, size);
    }
}