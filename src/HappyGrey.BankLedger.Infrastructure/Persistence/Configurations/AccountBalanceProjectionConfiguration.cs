using HappyGrey.BankLedger.Application.Persistence;
using HappyGrey.BankLedger.Domain.Accounts;
using HappyGrey.BankLedger.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HappyGrey.BankLedger.Infrastructure.Persistence.Configurations;

public sealed class AccountBalanceProjectionConfiguration : IEntityTypeConfiguration<AccountBalanceProjection>
{
    private static readonly DateTimeOffset SeededAt = new(2024, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public void Configure(EntityTypeBuilder<AccountBalanceProjection> builder)
    {
        builder.ToTable("AccountBalanceProjections");
        builder.HasKey(p => p.AccountId);

        builder.Property(p => p.AccountId)
            .HasConversion(id => id.Value, value => new AccountId(value))
            .ValueGeneratedNever();

        builder.Property(p => p.Currency).HasConversion<string>().HasMaxLength(3).IsRequired();
        builder.Property(p => p.Balance).HasColumnType("numeric(19,4)").IsRequired();
        builder.Property(p => p.UpdatedAt).IsRequired();

        builder.HasData(
            new AccountBalanceProjection { AccountId = SystemSuspenseAccountIds.For(Currency.Usd), Currency = Currency.Usd, Balance = 0m, UpdatedAt = SeededAt },
            new AccountBalanceProjection { AccountId = SystemSuspenseAccountIds.For(Currency.Eur), Currency = Currency.Eur, Balance = 0m, UpdatedAt = SeededAt },
            new AccountBalanceProjection { AccountId = SystemSuspenseAccountIds.For(Currency.Gbp), Currency = Currency.Gbp, Balance = 0m, UpdatedAt = SeededAt });
    }
}
