using HappyGrey.BankLedger.Application.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HappyGrey.BankLedger.Infrastructure.Persistence.Configurations;

public sealed class IdempotencyKeyConfiguration : IEntityTypeConfiguration<IdempotencyKey>
{
    public void Configure(EntityTypeBuilder<IdempotencyKey> builder)
    {
        builder.ToTable("IdempotencyKeys");

        // The primary key on Key is the actual race guard for concurrent duplicate requests (BR-5) —
        // see CommandDispatcher, which relies on the unique-violation this constraint produces.
        builder.HasKey(k => k.Key);
        builder.Property(k => k.Key).HasMaxLength(200).ValueGeneratedNever();

        builder.Property(k => k.RequestHash).HasMaxLength(64).IsRequired();
        builder.Property(k => k.OutcomeType).HasConversion<string>().HasMaxLength(10).IsRequired();
        builder.Property(k => k.ExceptionType).HasMaxLength(200);
        builder.Property(k => k.ResponseBody).HasColumnType("jsonb").IsRequired();
        builder.Property(k => k.CreatedAt).IsRequired();
    }
}
