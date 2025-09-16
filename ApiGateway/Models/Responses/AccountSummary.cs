namespace ApiGateway.Models.Responses;

public class AccountSummary
{
    public Guid CustomerId { get; set; }
    public DateTime GeneratedAt { get; set; }
    public CustomerInfo CustomerInfo { get; set; } = new();
    public TransactionSummary TransactionSummary { get; set; } = new();
    public DocumentStatus DocumentStatus { get; set; } = new();
}

public class CustomerInfo
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
}

public class TransactionSummary
{
    public int TotalTransactions { get; set; }
    public decimal TotalDeposits { get; set; }
    public decimal TotalWithdrawals { get; set; }
    public decimal CurrentBalance { get; set; }
    public DateTime? LastTransactionDate { get; set; }
}

public class TransactionInfo
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public string Type { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class DocumentStatus
{
    public int TotalDocuments { get; set; }
    public string Status { get; set; } = string.Empty;
}
