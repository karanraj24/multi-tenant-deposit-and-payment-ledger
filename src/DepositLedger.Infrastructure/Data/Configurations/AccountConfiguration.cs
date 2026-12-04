
using DepositLedger.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DepositLedger.Infrastructure.Data.Configurations;

public class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.HasKey(a => a.Id);

        builder.Property(a => a.AccountNumber)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(a => a.AccountHolderName)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(a => a.Balance)
            .HasPrecision(18, 2);

        builder.Property(account => account.Version)
            .IsConcurrencyToken()
            .IsRequired();

        builder.HasIndex(a => new { a.TenantId, a.AccountNumber })
            .IsUnique();
    }
}
