using DocumentService.Application.DTOs.Requests;
using DocumentService.Application.DTOs.Responses;

namespace DocumentService.Application.Interfaces
{
    public interface IDocumentService
    {
        Task<DocumentResponseDto> UploadDocumentAsync(UploadDocumentDto dto);
        Task<IEnumerable<DocumentResponseDto>> GetDocumentsByCustomerIdAsync(Guid customerId);
        Task<DocumentResponseDto?> GetDocumentByIdAsync(Guid documentId);
        Task<bool> DeleteDocumentAsync(Guid documentId);
    }
}