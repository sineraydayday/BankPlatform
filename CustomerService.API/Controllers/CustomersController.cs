using CustomerService.Application.DTOs.Requests;
using CustomerService.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CustomerService.API.Controllers;

[Route("api/[controller]")]
[ApiController]
public class CustomerController : ControllerBase
{
    private readonly ICustomerService _customerService;

    public CustomerController(ICustomerService customerService)
    {
        _customerService = customerService;
    }

    [HttpPost]
    public async Task<IActionResult> CreateAsync([FromForm] CreateCustomerDto dto)
    {
        var id = await _customerService.CreateAsync(dto);
        return CreatedAtRoute("GetCustomerById", new { id }, id
        );
    }

    [HttpPut]
    public async Task<IActionResult> UpdateAsync([FromForm] UpdateCustomerDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var result = await _customerService.UpdateAsync(dto);
        return Ok(result);
    }


    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteAsync(Guid id)
    {
        await _customerService.DeleteAsync(id);
        return NoContent();
    }

    [HttpGet("{id:guid}", Name = "GetCustomerById")]
    public async Task<IActionResult> GetByIdAsync(Guid id)
    {
        var customer = await _customerService.GetByIdAsync(id);
        if (customer == null)
            return NotFound();

        return Ok(customer);
    }

    [HttpGet]
    public async Task<IActionResult> GetAllAsync()
    {
        var customers = await _customerService.GetAllAsync();
        return Ok(customers);
    }
}