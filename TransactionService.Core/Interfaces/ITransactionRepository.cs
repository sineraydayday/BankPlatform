using TransactionService.Core.Entities;

namespace TransactionService.Core.Interfaces;

public interface ITransactionRepository
{
    Task<Guid> CreateAsync(Transaction model);
    Task<IEnumerable<Transaction>> GetByCustomerIdAsync(Guid customerId);
}