using DocumentService.Core.Interfaces;
using Microsoft.Extensions.Options;

namespace DocumentService.Infrastructure.FileStorage
{
    public class LocalFileStorageProvider : IFileStorageProvider
    {
        private readonly string _storageRoot;

        public LocalFileStorageProvider(IOptions<FileStorageOptions> options)
        {
            _storageRoot = options.Value.RootPath;
        }

        public async Task<string> SaveFileAsync(byte[] fileBytes, string fileName)
        {
            var folderPath = Path.Combine(_storageRoot, "documents");
            Directory.CreateDirectory(folderPath);

            var filePath = Path.Combine(folderPath, fileName);
            await File.WriteAllBytesAsync(filePath, fileBytes);

            // Return relative URL for frontend
            return $"/documents/{fileName}";
        }
    }
}