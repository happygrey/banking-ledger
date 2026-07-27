using HappyGrey.BankLedger.Domain.Accounts;
using HappyGrey.BankLedger.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HappyGrey.BankLedger.Infrastructure.Persistence.Configurations;

public sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    /// <summary>Fixed so migration snapshots stay deterministic — seed data must not depend on "now".</summary>
    private static readonly DateTimeOffset SeededAt = new(2024, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable("Accounts");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.Id)
            .HasConversion(id => id.Value, value => new AccountId(value))
            .ValueGeneratedNever();

        builder.Property(a => a.Currency).HasConversion<string>().HasMaxLength(3).IsRequired();
        builder.Property(a => a.Type).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(a => a.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(a => a.AllowNegativeBalance).IsRequired();
        builder.Property(a => a.CreatedAt).IsRequired();

        // The BRD names Version as an exposed Account field, so it's a plain app-visible int
        // (manually incremented in the domain), not Npgsql's opaque xmin convenience token.
        builder.Property(a => a.Version).IsConcurrencyToken().IsRequired();

        // Exactly one suspense account per currency — but this must NOT constrain customer accounts,
        // which are free to share a currency, so it's a partial index scoped to SystemSuspense rows.
        builder.HasIndex(a => a.Currency)
            .IsUnique()
            .HasFilter("\"Type\" = 'SystemSuspense'")
            .HasDatabaseName("IX_Accounts_Currency_SystemSuspense");

        builder.Ignore(a => a.DomainEvents);

        // Seed the per-currency system suspense accounts up front so deposit/withdrawal handlers
        // never need to lazily provision one and race a concurrent first-use of a currency.
        builder.HasData(
            Account.CreateSystemSuspense(Currency.Usd, SeededAt),
            Account.CreateSystemSuspense(Currency.Eur, SeededAt),
            Account.CreateSystemSuspense(Currency.Gbp, SeededAt));
    }
}
