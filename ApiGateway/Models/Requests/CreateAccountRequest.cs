namespace ApiGateway.Models.Requests;

public class CreateAccountRequest
{
    public Guid CustomerId { get; set; }
    public decimal InitialDeposit { get; set; }
}
