using Microsoft.AspNetCore.Http;
using System.Linq;

namespace CustomerService.Application.Validations;

public static class ImageValidator
{
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png"];
    private static readonly string[] AllowedContentTypes = ["image/jpeg", "image/png"];
    private const long MaxFileSize = 2 * 1024 * 1024;

    public static bool IsValidImage(IFormFile file, out string error)
    {
        error = string.Empty;

        if (file == null)
        {
            error = "File is required.";
            return false;
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
        {
            error = $"Invalid file extension. Allowed: {string.Join(", ", AllowedExtensions)}";
            return false;
        }

        if (!AllowedContentTypes.Contains(file.ContentType))
        {
            error = $"Invalid content type. Allowed: {string.Join(", ", AllowedContentTypes)}";
            return false;
        }

        if (file.Length > MaxFileSize)
        {
            error = $"File size exceeds {MaxFileSize / (1024 * 1024)} MB.";
            return false;
        }

        return true;
    }
}
