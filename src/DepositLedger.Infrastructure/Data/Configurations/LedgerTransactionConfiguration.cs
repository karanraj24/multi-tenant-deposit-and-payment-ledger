using DepositLedger.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DepositLedger.Infrastructure.Data.Configurations;

public class LedgerTransactionConfiguration
    : IEntityTypeConfiguration<LedgerTransaction>
{
    public void Configure(
        EntityTypeBuilder<LedgerTransaction> builder)
    {
        builder.HasKey(transaction => transaction.Id);

        builder.Property(transaction => transaction.Amount)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(transaction => transaction.Type)
            .IsRequired();

        builder.Property(transaction => transaction.Description)
            .HasMaxLength(500);

        builder.Property(transaction => transaction.CreatedAt)
            .IsRequired();

        builder.HasOne(transaction => transaction.Tenant)
            .WithMany()
            .HasForeignKey(transaction => transaction.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(transaction => transaction.Account)
            .WithMany()
            .HasForeignKey(transaction => transaction.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(transaction => new
        {
            transaction.TenantId,
            transaction.AccountId,
            transaction.CreatedAt
        });
    }
}