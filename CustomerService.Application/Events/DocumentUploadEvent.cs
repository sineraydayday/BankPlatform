namespace CustomerService.Application.Events
{
    public class DocumentUploadedEvent
    {
        public Guid DocumentId { get; set; }
        public Guid CustomerId { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string DocumentType { get; set; } = string.Empty;
        public DateTime UploadedAt { get; set; }
    }
}