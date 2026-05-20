using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WalletApp.API.Models.Entities;

namespace WalletApp.API.Data.Configurations;

public class WalletConfiguration : IEntityTypeConfiguration<Wallet>
{
    public void Configure(EntityTypeBuilder<Wallet> builder)
    {
        builder.HasKey(w => w.Id);
        builder.Property(w => w.Balance).HasColumnType("decimal(19,4)").IsRequired();
        builder.Property(w => w.Currency).HasMaxLength(10).IsRequired();

        // Optimistic concurrency — service must update RowVersion on every write
        builder.Property(w => w.RowVersion).IsConcurrencyToken();

        builder.HasMany(w => w.LedgerEntries)
            .WithOne(e => e.Wallet)
            .HasForeignKey(e => e.WalletId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
