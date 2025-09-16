using CustomerService.Core.Entities;
using CustomerService.Core.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CustomerService.Infrastructure.Repositories;

public class CustomerRepository : ICustomerRepository
{
    private readonly CustomerDbContext _db;

    public CustomerRepository(CustomerDbContext db)
    {
        _db = db;
    }

    public async Task<Guid> CreateAsync(Customer model)
    {
        await _db.Customers.AddAsync(model);
        await _db.SaveChangesAsync();
        return model.Id;
    }

    public async Task UpdateAsync(Customer model)
    {
        _db.Customers.Update(model);
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var entity = await _db.Customers.FindAsync(id);
        if (entity != null)
        {
            _db.Customers.Remove(entity);
            await _db.SaveChangesAsync();
        }
    }

    public async Task<Customer?> GetByIdAsync(Guid id)
    {
        return await _db.Customers.FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<IEnumerable<Customer>> GetAllAsync()
    {
        return await _db.Customers.ToListAsync();
    }

}