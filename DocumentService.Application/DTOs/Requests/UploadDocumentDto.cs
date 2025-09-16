using DocumentService.Core.Enums;

namespace DocumentService.Application.DTOs.Requests
{
    public class UploadDocumentDto
    {
        public Guid CustomerId { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string FileType { get; set; } = string.Empty;
        public long FileSize { get; set; }
        public byte[] FileBytes { get; set; } = Array.Empty<byte>();
        public DocumentType DocumentType { get; set; }
        public string UploadedBy { get; set; } = string.Empty;
    }
}