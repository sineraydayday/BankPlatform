using CustomerService.Application.DTOs.Requests;
using CustomerService.Application.DTOs.Responses;

namespace CustomerService.Application.Interfaces;

public interface ICustomerService
{
    Task<Guid> CreateAsync(CreateCustomerDto dto);
    Task<CustomerResponseDto> UpdateAsync(UpdateCustomerDto dto);
    Task DeleteAsync(Guid id);
    Task<CustomerResponseDto?> GetByIdAsync(Guid id);
    Task<IEnumerable<CustomerResponseDto>> GetAllAsync();
}