using TransactionService.Core.Enums;

namespace TransactionService.Application.DTOs.Requests;

public class CreateTransactionDto
{
    public Guid CustomerId { get; set; }
    public TransactionType Type { get; set; }
    public decimal Amount { get; set; }
}