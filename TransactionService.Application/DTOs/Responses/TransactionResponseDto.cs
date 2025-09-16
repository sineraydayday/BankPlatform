using TransactionService.Core.Enums;

namespace TransactionService.Application.DTOs.Responses;

public class TransactionResponseDto
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public TransactionType Type { get; set; }
    public decimal Amount { get; set; }
    public DateTime CreatedAt { get; set; }
}