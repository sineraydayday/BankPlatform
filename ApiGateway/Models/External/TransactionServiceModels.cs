namespace ApiGateway.Models.External;

public class TransactionServiceResponse
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public string Type { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateTransactionRequest
{
    public Guid CustomerId { get; set; }
    public string Type { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}
