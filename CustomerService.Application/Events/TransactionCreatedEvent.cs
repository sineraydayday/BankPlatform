
namespace CustomerService.Application.Events
{
    public class TransactionCreatedEvent
    {
        public Guid TransactionId { get; set; }
        public Guid CustomerId { get; set; }
        public string Type { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
