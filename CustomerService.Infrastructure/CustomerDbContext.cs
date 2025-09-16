using CustomerService.Core.Entities;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Reflection.Emit;

namespace CustomerService.Infrastructure;

public class CustomerDbContext : DbContext
{
    public DbSet<Customer> Customers => Set<Customer>();

    public CustomerDbContext(DbContextOptions<CustomerDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("CUSTOMER");

        modelBuilder.Entity<Customer>(b =>
        {
            b.ToTable("CUSTOMERS");

            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnName("ID");

            b.Property(x => x.FirstName)
                .HasColumnName("FIRST_NAME")
                .HasMaxLength(100)
                .IsRequired();

            b.Property(x => x.LastName)
                .HasColumnName("LAST_NAME")
                .HasMaxLength(100)
                .IsRequired();

            b.Property(x => x.Email)
                .HasColumnName("EMAIL")
                .HasMaxLength(255)
                .IsRequired();

            b.Property(x => x.Phone)
                .HasColumnName("PHONE")
                .HasMaxLength(32);
            b.Property(x => x.ImageUrl)
                .HasColumnName("IMAGE_URL")
                .HasMaxLength(500)
                .IsRequired(false);

            b.Property(x => x.CreatedAt)
                .HasColumnName("CREATED_AT")
                .HasColumnType("TIMESTAMP(7)")
                .IsRequired();

            b.Property(x => x.UpdatedAt)
                .HasColumnName("UPDATED_AT")
                .HasColumnType("TIMESTAMP(7)")
                .IsRequired();

            b.HasIndex(x => x.Email)
                .HasDatabaseName("IX_CUSTOMERS_EMAIL")
                .IsUnique();
        });

        base.OnModelCreating(modelBuilder);
    }
}