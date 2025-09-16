using TransactionService.Application.DTOs.Requests;
using TransactionService.Application.DTOs.Responses;

namespace TransactionService.Application.Interfaces;

public interface ITransactionService
{
    Task<Guid> CreateAsync(CreateTransactionDto dto);
    Task<IEnumerable<TransactionResponseDto>> GetByCustomerIdAsync(Guid customerId);
}