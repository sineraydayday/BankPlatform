using CustomerService.Core.Entities;

namespace CustomerService.Core.Interfaces;

public interface ICustomerRepository
{
    Task<Guid> CreateAsync(Customer model);
    Task UpdateAsync(Customer model);
    Task DeleteAsync(Guid id);
    Task<Customer?> GetByIdAsync(Guid id);
    Task<IEnumerable<Customer>> GetAllAsync();
}