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

        // Unique index prevents duplicate cached responses for the same (key, endpoint) pair
        builder.HasIndex(k => new { k.Key, k.Endpoint }).IsUnique();
    }
}
