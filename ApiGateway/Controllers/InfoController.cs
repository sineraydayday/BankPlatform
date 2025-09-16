using Microsoft.AspNetCore.Mvc;

namespace ApiGateway.Controllers;

[ApiController]
[Route("api/[controller]")]
public class InfoController : ControllerBase
{
    [HttpGet]
    public IActionResult GetApiInfo()
    {
        return Ok(new
        {
            Name = "Bank Platform API Gateway",
            Version = "1.0.0",
            Description = "Centralized API Gateway for Bank Platform Microservices",
            Endpoints = new
            {
                CustomerService = "/api/customers",
                TransactionService = "/api/transactions", 
                DocumentService = "/api/documents"
            },
            Features = new[]
            {
                "Load Balancing",
                "Rate Limiting", 
                "Circuit Breaker",
                "Health Checks",
                "JWT Authentication",
                "Swagger Documentation"
            },
            Documentation = "/swagger"
        });
    }

    [HttpGet("services")]
    public IActionResult GetServices()
    {
        return Ok(new
        {
            Services = new[]
            {
                new
                {
                    Name = "Customer Service",
                    Path = "/api/customers",
                    Description = "Customer profile management and photo uploads",
                    Methods = new[] { "GET", "POST", "PUT", "DELETE" }
                },
                new
                {
                    Name = "Transaction Service", 
                    Path = "/api/transactions",
                    Description = "Banking transaction processing and event publishing",
                    Methods = new[] { "GET", "POST" }
                },
                new
                {
                    Name = "Document Service",
                    Path = "/api/documents", 
                    Description = "Document upload and management for loan applications",
                    Methods = new[] { "GET", "POST", "DELETE" }
                }
            }
        });
    }
}
