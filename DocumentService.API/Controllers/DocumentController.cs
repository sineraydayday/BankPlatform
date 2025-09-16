using DocumentService.Application.DTOs.Requests;
using DocumentService.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace DocumentService.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DocumentController : ControllerBase
    {
        private readonly IDocumentService _documentService;

        public DocumentController(IDocumentService documentService)
        {
            _documentService = documentService;
        }

        [HttpPost("upload")]
        public async Task<IActionResult> UploadDocument([FromBody] UploadDocumentDto dto)
        {
            var result = await _documentService.UploadDocumentAsync(dto);
            return CreatedAtAction(nameof(GetDocumentById), new { documentId = result.Id }, result);
        }

        [HttpGet("customer/{customerId}")]
        public async Task<IActionResult> GetDocumentsByCustomerId(Guid customerId)
        {
            var results = await _documentService.GetDocumentsByCustomerIdAsync(customerId);
            return Ok(results);
        }

        [HttpGet("{documentId}")]
        public async Task<IActionResult> GetDocumentById(Guid documentId)
        {
            var result = await _documentService.GetDocumentByIdAsync(documentId);
            if (result == null) return NotFound();
            return Ok(result);
        }

        [HttpDelete("{documentId}")]
        public async Task<IActionResult> DeleteDocument(Guid documentId)
        {
            var success = await _documentService.DeleteDocumentAsync(documentId);
            if (!success) return NotFound();
            return NoContent();
        }
    }
}