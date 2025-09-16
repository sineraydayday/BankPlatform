using Microsoft.AspNetCore.Mvc;
using TransactionService.Application.DTOs.Requests;
using TransactionService.Application.DTOs.Responses;
using TransactionService.Application.Interfaces;

namespace TransactionServive.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TransactionsController : ControllerBase
    {
        private readonly ITransactionService _service;
        private readonly ILogger<TransactionsController> _logger;

        public TransactionsController(ITransactionService service, ILogger<TransactionsController> logger)
        {
            _service = service;
            _logger = logger;
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateTransactionDto dto)
        {
            try
            {
                var id = await _service.CreateAsync(dto);
                return CreatedAtAction(nameof(GetByCustomerId), new { customerId = dto.CustomerId }, id);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid request data");
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating transaction");
                return StatusCode(500, "Internal server error");
            }
        }

        [HttpGet("customer/{customerId}")]
        public async Task<ActionResult<IEnumerable<TransactionResponseDto>>> GetByCustomerId(Guid customerId)
        {
            try
            {
                var transactions = await _service.GetByCustomerIdAsync(customerId);
                return Ok(transactions);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving transactions for {CustomerId}", customerId);
                return StatusCode(500, "Internal server error");
            }
        }
    }
}