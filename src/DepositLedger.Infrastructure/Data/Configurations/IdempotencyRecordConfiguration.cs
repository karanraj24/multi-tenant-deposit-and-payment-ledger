
using DepositLedger.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DepositLedger.Infrastructure.Data.Configurations;

public class IdempotencyRecordConfiguration
    : IEntityTypeConfiguration<IdempotencyRecord>
{
    public void Configure(
        EntityTypeBuilder<IdempotencyRecord> builder)
    {
        builder.HasKey(record => record.Id);

        builder.Property(record => record.Key)
            .HasMaxLength(128)
            .IsRequired();

        builder.Property(record => record.RequestHash)
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(record => record.CreatedAt)
            .IsRequired();

        builder.Property(record => record.ExpiresAt)
            .IsRequired();

        builder.HasIndex(record => new
        {
            record.TenantId,
            record.Key
        }).IsUnique();

        builder.HasOne(record => record.Tenant)
            .WithMany()
            .HasForeignKey(record => record.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(record => record.Transaction)
            .WithMany()
            .HasForeignKey(record => record.TransactionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
