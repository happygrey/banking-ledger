using HappyGrey.BankLedger.Domain.Transactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HappyGrey.BankLedger.Infrastructure.Persistence.Configurations;

public sealed class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder.ToTable("Transactions");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.Id)
            .HasConversion(id => id.Value, value => new TransactionId(value))
            .ValueGeneratedNever();

        builder.Property(t => t.Type).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(t => t.CreatedAt).IsRequired();

        builder.Property(t => t.ReversalOfTransactionId)
            .HasConversion(
                id => id.HasValue ? id.Value.Value : (Guid?)null,
                value => value.HasValue ? new TransactionId(value.Value) : (TransactionId?)null);

        // JournalEntry is a real entity with its own table/FK (not OwnsMany) so the Dapper read side
        // can query it directly; encapsulation is preserved by binding the navigation to the private
        // `_entries` backing field instead of the public read-only `Entries` property.
        builder.HasMany(t => t.Entries)
            .WithOne()
            .HasForeignKey(e => e.TransactionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Metadata.FindNavigation(nameof(Transaction.Entries))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);

        builder.Ignore(t => t.DomainEvents);

        builder.HasIndex(t => t.CreatedAt);

        // The real, race-free guard against double-reversal (Postgres treats each NULL as distinct,
        // so this only constrains rows that actually reference an original transaction).
        builder.HasIndex(t => t.ReversalOfTransactionId).IsUnique();
    }
}
