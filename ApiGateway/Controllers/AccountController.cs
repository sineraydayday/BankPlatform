using ApiGateway.Models.Requests;
using ApiGateway.Models.Responses;
using ApiGateway.Models.Internal;
using ApiGateway.Models.External;
using Microsoft.AspNetCore.Mvc;
using AutoMapper;
using System.Text.Json;

namespace ApiGateway.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AccountController : ControllerBase
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<AccountController> _logger;
    private readonly IMapper _mapper;

    public AccountController(HttpClient httpClient, ILogger<AccountController> logger, IMapper mapper)
    {
        _httpClient = httpClient;
        _logger = logger;
        _mapper = mapper;
    }

    [HttpPost("create")]
    public async Task<IActionResult> CreateAccount([FromBody] CreateAccountRequest request)
    {
        try
        {
            _logger.LogInformation("Starting account creation process for customer {CustomerId}", request.CustomerId);

            var accountCreationResult = new AccountCreationResult
            {
                CustomerId = request.CustomerId,
                Timestamp = DateTime.UtcNow,
                Steps = new List<AccountCreationStep>()
            };

            var step1 = new AccountCreationStep
            {
                Step = "Customer Validation",
                Status = "In Progress",
                Timestamp = DateTime.UtcNow
            };
            accountCreationResult.Steps.Add(step1);

            var customerValidationResult = await ValidateCustomerAsync(request.CustomerId);
            step1.Status = customerValidationResult.IsValid ? "Completed" : "Failed";
            step1.Details = customerValidationResult.Message;

            if (!customerValidationResult.IsValid)
            {
                accountCreationResult.Status = "Failed";
                accountCreationResult.ErrorMessage = "Customer validation failed";
                return BadRequest(accountCreationResult);
            }

            var step2 = new AccountCreationStep
            {
                Step = "Document Verification",
                Status = "In Progress",
                Timestamp = DateTime.UtcNow
            };
            accountCreationResult.Steps.Add(step2);

            var documentVerificationResult = await VerifyDocumentsAsync(request.CustomerId);
            step2.Status = documentVerificationResult.IsValid ? "Completed" : "Failed";
            step2.Details = documentVerificationResult.Message;

            if (!documentVerificationResult.IsValid)
            {
                accountCreationResult.Status = "Failed";
                accountCreationResult.ErrorMessage = "Document verification failed";
                return BadRequest(accountCreationResult);
            }

            var step3 = new AccountCreationStep
            {
                Step = "Initial Transaction",
                Status = "In Progress",
                Timestamp = DateTime.UtcNow
            };
            accountCreationResult.Steps.Add(step3);

            var initialTransactionResult = await CreateInitialTransactionAsync(request.CustomerId, request.InitialDeposit);
            step3.Status = initialTransactionResult.IsSuccess ? "Completed" : "Failed";
            step3.Details = initialTransactionResult.Message;

            if (!initialTransactionResult.IsSuccess)
            {
                accountCreationResult.Status = "Failed";
                accountCreationResult.ErrorMessage = "Initial transaction failed";
                return BadRequest(accountCreationResult);
            }

            accountCreationResult.Status = "Completed";
            accountCreationResult.AccountNumber = GenerateAccountNumber();
            accountCreationResult.CompletedAt = DateTime.UtcNow;

            _logger.LogInformation("Account creation completed successfully for customer {CustomerId}, account {AccountNumber}", 
                request.CustomerId, accountCreationResult.AccountNumber);

            return Ok(accountCreationResult);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during account creation for customer {CustomerId}", request.CustomerId);
            return StatusCode(500, new { Error = "Internal server error during account creation" });
        }
    }

    [HttpGet("{customerId}/summary")]
    public async Task<IActionResult> GetAccountSummary(Guid customerId)
    {
        try
        {
            _logger.LogInformation("Retrieving account summary for customer {CustomerId}", customerId);

            var summary = new AccountSummary
            {
                CustomerId = customerId,
                GeneratedAt = DateTime.UtcNow
            };

            var customerInfo = await GetCustomerInfoAsync(customerId);
            var transactionHistory = await GetTransactionHistoryAsync(customerId);
            var documentStatus = await GetDocumentStatusAsync(customerId);

            summary.CustomerInfo = customerInfo;
            summary.TransactionSummary = new TransactionSummary
            {
                TotalTransactions = transactionHistory.Count,
                TotalDeposits = transactionHistory.Where(t => t.Type == "Deposit").Sum(t => t.Amount),
                TotalWithdrawals = transactionHistory.Where(t => t.Type == "Withdrawal").Sum(t => t.Amount),
                CurrentBalance = transactionHistory.Where(t => t.Type == "Deposit").Sum(t => t.Amount) - 
                               transactionHistory.Where(t => t.Type == "Withdrawal").Sum(t => t.Amount),
                LastTransactionDate = transactionHistory.OrderByDescending(t => t.CreatedAt).FirstOrDefault()?.CreatedAt
            };
            summary.DocumentStatus = documentStatus;

            return Ok(summary);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving account summary for customer {CustomerId}", customerId);
            return StatusCode(500, new { Error = "Internal server error retrieving account summary" });
        }
    }

    private async Task<ValidationResult> ValidateCustomerAsync(Guid customerId)
    {
        try
        {
            var response = await _httpClient.GetAsync($"http://customer-service:8080/api/customers/{customerId}");
            if (response.IsSuccessStatusCode)
            {
                return new ValidationResult { IsValid = true, Message = "Customer exists and is valid" };
            }
            return new ValidationResult { IsValid = false, Message = "Customer not found" };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating customer {CustomerId}", customerId);
            return new ValidationResult { IsValid = false, Message = "Customer validation service unavailable" };
        }
    }

    private async Task<ValidationResult> VerifyDocumentsAsync(Guid customerId)
    {
        try
        {
            var response = await _httpClient.GetAsync($"http://document-service:8080/api/documents/customer/{customerId}");
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                var documents = JsonSerializer.Deserialize<List<object>>(content);
                
                if (documents != null && documents.Count >= 2)
                {
                    return new ValidationResult { IsValid = true, Message = $"Found {documents.Count} documents" };
                }
                return new ValidationResult { IsValid = false, Message = "Insufficient documents for account creation" };
            }
            return new ValidationResult { IsValid = false, Message = "No documents found" };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error verifying documents for customer {CustomerId}", customerId);
            return new ValidationResult { IsValid = false, Message = "Document verification service unavailable" };
        }
    }

    private async Task<TransactionResult> CreateInitialTransactionAsync(Guid customerId, decimal amount)
    {
        try
        {
            var transactionRequest = new CreateTransactionRequest
            {
                CustomerId = customerId,
                Type = "Deposit",
                Amount = amount
            };

            var json = JsonSerializer.Serialize(transactionRequest);
            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
            
            var response = await _httpClient.PostAsync("http://transaction-service:8080/api/transactions", content);
            
            if (response.IsSuccessStatusCode)
            {
                return new TransactionResult { IsSuccess = true, Message = "Initial deposit transaction created" };
            }
            return new TransactionResult { IsSuccess = false, Message = "Failed to create initial transaction" };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating initial transaction for customer {CustomerId}", customerId);
            return new TransactionResult { IsSuccess = false, Message = "Transaction service unavailable" };
        }
    }

    private async Task<CustomerInfo> GetCustomerInfoAsync(Guid customerId)
    {
        try
        {
            var response = await _httpClient.GetAsync($"http://customer-service:8080/api/customers/{customerId}");
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                var customerServiceResponse = JsonSerializer.Deserialize<CustomerServiceResponse>(content);
                return _mapper.Map<CustomerInfo>(customerServiceResponse);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving customer info for {CustomerId}", customerId);
        }
        return new CustomerInfo { Id = customerId, Name = "Unknown" };
    }

    private async Task<List<TransactionInfo>> GetTransactionHistoryAsync(Guid customerId)
    {
        try
        {
            var response = await _httpClient.GetAsync($"http://transaction-service:8080/api/transactions/customer/{customerId}");
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                var transactionServiceResponses = JsonSerializer.Deserialize<List<TransactionServiceResponse>>(content) ?? new List<TransactionServiceResponse>();
                return _mapper.Map<List<TransactionInfo>>(transactionServiceResponses);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving transaction history for {CustomerId}", customerId);
        }
        return new List<TransactionInfo>();
    }

    private async Task<DocumentStatus> GetDocumentStatusAsync(Guid customerId)
    {
        try
        {
            var response = await _httpClient.GetAsync($"http://document-service:8080/api/documents/customer/{customerId}");
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                var documents = JsonSerializer.Deserialize<List<DocumentServiceResponse>>(content) ?? new List<DocumentServiceResponse>();
                return _mapper.Map<DocumentStatus>(documents);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving document status for {CustomerId}", customerId);
        }
        return new DocumentStatus { TotalDocuments = 0, Status = "Unknown" };
    }

    private string GenerateAccountNumber()
    {
        var random = new Random();
        return $"ACC{DateTime.Now:yyyyMMdd}{random.Next(1000, 9999)}";
    }
}
