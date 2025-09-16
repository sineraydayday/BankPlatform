namespace ApiGateway.Models.Internal;

public class ValidationResult
{
    public bool IsValid { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class TransactionResult
{
    public bool IsSuccess { get; set; }
    public string Message { get; set; } = string.Empty;
}
