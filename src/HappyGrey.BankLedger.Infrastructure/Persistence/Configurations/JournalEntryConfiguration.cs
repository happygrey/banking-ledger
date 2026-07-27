using HappyGrey.BankLedger.Domain.Accounts;
using HappyGrey.BankLedger.Domain.Transactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HappyGrey.BankLedger.Infrastructure.Persistence.Configurations;

public sealed class JournalEntryConfiguration : IEntityTypeConfiguration<JournalEntry>
{
    public void Configure(EntityTypeBuilder<JournalEntry> builder)
    {
        builder.ToTable("JournalEntries", t => t.HasCheckConstraint("CK_JournalEntries_Amount_Positive", "\"Amount\" > 0"));
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .HasConversion(id => id.Value, value => new JournalEntryId(value))
            .ValueGeneratedNever();

        builder.Property(e => e.TransactionId)
            .HasConversion(id => id.Value, value => new TransactionId(value))
            .IsRequired();

        builder.Property(e => e.AccountId)
            .HasConversion(id => id.Value, value => new AccountId(value))
            .IsRequired();

        builder.Property(e => e.Direction).HasConversion<string>().HasMaxLength(10).IsRequired();

        // Money is a value object mapped inline as a complex type — real columns on this table,
        // no separate owned-entity table/FK ceremony.
        builder.ComplexProperty(e => e.Amount, money =>
        {
            money.Property(m => m.Amount).HasColumnName("Amount").HasColumnType("numeric(19,4)").IsRequired();
            money.Property(m => m.Currency).HasColumnName("Currency").HasConversion<string>().HasMaxLength(3).IsRequired();
        });

        builder.Property(e => e.CreatedAt).IsRequired();

        builder.HasIndex(e => new { e.AccountId, e.CreatedAt });
        builder.HasIndex(e => new { e.AccountId, e.TransactionId });
    }
}
