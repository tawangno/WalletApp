using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WalletApp.API.Models.Entities;

namespace WalletApp.API.Data.Configurations;

public class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Amount).HasColumnType("decimal(19,4)").IsRequired();
        builder.Property(t => t.Currency).HasMaxLength(10).IsRequired();
        builder.Property(t => t.IdempotencyKey).HasMaxLength(256);
        // Uniqueness is enforced per user in IdempotencyKeys; this index is for lookups only
        builder.HasIndex(t => t.IdempotencyKey);
        builder.HasIndex(t => t.SourceWalletId);
        builder.HasIndex(t => t.DestinationWalletId);
        builder.HasIndex(t => t.CreatedAt);

        builder.HasOne(t => t.SourceWallet)
            .WithMany()
            .HasForeignKey(t => t.SourceWalletId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.DestinationWallet)
            .WithMany()
            .HasForeignKey(t => t.DestinationWalletId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
