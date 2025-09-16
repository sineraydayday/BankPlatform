using TransactionService.Core.Entities;
using TransactionService.Core.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace TransactionService.Infrastructure.Repositories;

public class TransactionRepository : ITransactionRepository
{
    private readonly TransactionDbContext _db;

    public TransactionRepository(TransactionDbContext db)
    {
        _db = db;
    }

    public async Task<Guid> CreateAsync(Transaction model)
    {
        await _db.Transactions.AddAsync(model);
        await _db.SaveChangesAsync();
        return model.Id;
    }

    public async Task<IEnumerable<Transaction>> GetByCustomerIdAsync(Guid customerId)
    {
        return await _db.Transactions
            .Where(t => t.CustomerId == customerId)
            .ToListAsync();
    }
}