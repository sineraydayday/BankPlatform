using Microsoft.AspNetCore.Http;

namespace CustomerService.Application.DTOs.Requests;

public class UpdateCustomerDto
{
    public Guid Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public IFormFile? Photo { get; set; }
}