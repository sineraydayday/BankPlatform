using DocumentService.Application.DTOs.Requests;
using DocumentService.Application.DTOs.Responses;
using DocumentService.Application.Interfaces;
using DocumentService.Core.Interfaces;
using Document = DocumentService.Core.Entities.Document;

namespace DocumentService.Application.Services
{
    public class DocumentService : IDocumentService
    {
        private readonly IDocumentRepository _documentRepository;
        private readonly IFileStorageProvider _fileStorageProvider;

        public DocumentService(IDocumentRepository documentRepository, IFileStorageProvider fileStorageProvider)
        {
            _documentRepository = documentRepository;
            _fileStorageProvider = fileStorageProvider;
        }

        public async Task<DocumentResponseDto> UploadDocumentAsync(UploadDocumentDto dto)
        {
            var filePath = await _fileStorageProvider.SaveFileAsync(dto.FileBytes, dto.FileName);

            var document = new Document
            {
                Id = Guid.NewGuid(),
                CustomerId = dto.CustomerId,
                FileName = dto.FileName,
                FileType = dto.FileType,
                FileSize = dto.FileSize,
                FilePath = filePath,
                Type = dto.DocumentType,
                UploadedBy = dto.UploadedBy,
                UploadedAt = DateTime.UtcNow
            };

            await _documentRepository.CreateAsync(document);

            return new DocumentResponseDto
            {
                Id = document.Id,
                CustomerId = document.CustomerId,
                FileName = document.FileName,
                FileType = document.FileType,
                FileSize = document.FileSize,
                FilePath = document.FilePath,
                DocumentType = document.Type,
                UploadedBy = document.UploadedBy,
                UploadedAt = document.UploadedAt
            };
        }

        public async Task<IEnumerable<DocumentResponseDto>> GetDocumentsByCustomerIdAsync(Guid customerId)
        {
            var documents = await _documentRepository.GetByCustomerIdAsync(customerId);

            return documents.Select(d => new DocumentResponseDto
            {
                Id = d.Id,
                CustomerId = d.CustomerId,
                FileName = d.FileName,
                FileType = d.FileType,
                FileSize = d.FileSize,
                FilePath = d.FilePath,
                DocumentType = d.Type,
                UploadedBy = d.UploadedBy,
                UploadedAt = d.UploadedAt
            });
        }

        public async Task<DocumentResponseDto?> GetDocumentByIdAsync(Guid documentId)
        {
            var document = await _documentRepository.GetByIdAsync(documentId);
            if (document == null) return null;

            return new DocumentResponseDto
            {
                Id = document.Id,
                CustomerId = document.CustomerId,
                FileName = document.FileName,
                FileType = document.FileType,
                FileSize = document.FileSize,
                FilePath = document.FilePath,
                DocumentType = document.Type,
                UploadedBy = document.UploadedBy,
                UploadedAt = document.UploadedAt
            };
        }

        public async Task<bool> DeleteDocumentAsync(Guid documentId)
        {
            return await _documentRepository.DeleteAsync(documentId);
        }
    }
}
