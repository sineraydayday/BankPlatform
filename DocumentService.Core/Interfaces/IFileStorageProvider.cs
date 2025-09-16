namespace DocumentService.Core.Interfaces;

public interface IFileStorageProvider
{
    Task<string> SaveFileAsync(byte[] fileBytes, string fileName);
}