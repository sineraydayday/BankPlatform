using Microsoft.EntityFrameworkCore;
using Transaction = TransactionService.Core.Entities.Transaction;

namespace TransactionService.Infrastructure;

public class TransactionDbContext : DbContext
{
    public DbSet<Transaction> Transactions => Set<Transaction>();

    public TransactionDbContext(DbContextOptions<TransactionDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("TXN_USER");

        modelBuilder.Entity<Transaction>(b =>
        {
            b.ToTable("TRANSACTIONS");

            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnName("ID");

            b.Property(x => x.CustomerId)
                .HasColumnName("CUSTOMER_ID")
                .IsRequired();

            b.Property(x => x.Type)
                .HasColumnName("TYPE")
                .HasConversion<string>()
                .HasMaxLength(50)
                .IsRequired();

            b.Property(x => x.Amount)
                .HasColumnName("AMOUNT")
                .HasColumnType("DECIMAL(18,2)")
                .IsRequired();

            b.Property(x => x.CreatedAt)
                .HasColumnName("CREATED_AT")
                .HasColumnType("TIMESTAMP(7)")
                .IsRequired();
        });

        base.OnModelCreating(modelBuilder);
    }

}