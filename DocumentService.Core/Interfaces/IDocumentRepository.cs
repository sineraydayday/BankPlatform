using DocumentService.Core.Entities;

namespace DocumentService.Core.Interfaces
{
    public interface IDocumentRepository
    {
        Task<Guid> CreateAsync(Document model);
        Task<IEnumerable<Document>> GetByCustomerIdAsync(Guid customerId);
        Task<Document?> GetByIdAsync(Guid documentId);
        Task<bool> DeleteAsync(Guid documentId);
    }
}