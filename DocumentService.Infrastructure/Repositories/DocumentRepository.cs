using DocumentService.Core.Entities;
using DocumentService.Core.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DocumentService.Infrastructure.Repositories
{
    public class DocumentRepository : IDocumentRepository
    {
        private readonly DocumentDbContext _context;

        public DocumentRepository(DocumentDbContext context)
        {
            _context = context;
        }

        public async Task<Guid> CreateAsync(Document model)
        {
            _context.Documents.Add(model);
            await _context.SaveChangesAsync();
            return model.Id;
        }

        public async Task<IEnumerable<Document>> GetByCustomerIdAsync(Guid customerId)
        {
            return await _context.Documents
                .Where(d => d.CustomerId == customerId)
                .ToListAsync();
        }

        public async Task<Document?> GetByIdAsync(Guid documentId)
        {
            return await _context.Documents
                .FirstOrDefaultAsync(d => d.Id == documentId);
        }

        public async Task<bool> DeleteAsync(Guid documentId)
        {
            var document = await _context.Documents.FindAsync(documentId);
            if (document == null) return false;

            _context.Documents.Remove(document);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}