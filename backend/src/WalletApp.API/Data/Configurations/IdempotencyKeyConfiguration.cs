using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WalletApp.API.Models.Entities;

namespace WalletApp.API.Data.Configurations;

public class IdempotencyKeyConfiguration : IEntityTypeConfiguration<IdempotencyKey>
{
    public void Configure(EntityTypeBuilder<IdempotencyKey> builder)
    {
        builder.HasKey(k => k.Id);
        builder.Property(k => k.Key).HasMaxLength(256).IsRequired();
        builder.Property(k => k.Endpoint).HasMaxLength(100).IsRequired();

        builder.Property(k => k.RequestHash).HasMaxLength(64).IsRequired();

        // Keys are scoped per user: two users may pick the same key without seeing each other's results
        builder.HasIndex(k => new { k.UserId, k.Endpoint, k.Key }).IsUnique();
    }
}
