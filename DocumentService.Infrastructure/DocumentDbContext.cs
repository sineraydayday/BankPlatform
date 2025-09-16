using DocumentService.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace DocumentService.Infrastructure
{
    public class DocumentDbContext : DbContext
    {
        public DbSet<Document> Documents => Set<Document>();
        public DocumentDbContext() { }
        public DocumentDbContext(DbContextOptions<DocumentDbContext> options)
            : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema("DOC_USER");

            modelBuilder.Entity<Document>(b =>
            {
                b.ToTable("DOCUMENTS");

                b.HasKey(x => x.Id);
                b.Property(x => x.Id)
                    .HasColumnName("ID");

                b.Property(x => x.FileName)
                    .HasColumnName("FILE_NAME")
                    .HasMaxLength(255)
                    .IsRequired();

                b.Property(x => x.FilePath)
                    .HasColumnName("FILE_PATH")
                    .HasMaxLength(500)
                    .IsRequired();

                b.Property(x => x.UploadedBy)
                    .HasColumnName("UPLOADED_BY")
                    .HasMaxLength(100)
                    .IsRequired();

                b.Property(x => x.UploadedAt)
                    .HasColumnName("UPLOADED_AT")
                    .HasColumnType("TIMESTAMP(7)")
                    .IsRequired();
            });

            base.OnModelCreating(modelBuilder);
        }
    }
}