

namespace CustomerService.Application.Events
{
    public class CustomerDeletedEvent
    {
        public Guid CustomerId { get; set; }
        public DateTime DeletedAt { get; set; }
    }
}
