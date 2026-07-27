using FluentAssertions;
using HappyGrey.BankLedger.Domain.Accounts;
using HappyGrey.BankLedger.Domain.Common;
using HappyGrey.BankLedger.Domain.Exceptions;
using HappyGrey.BankLedger.Domain.Transactions;
using HappyGrey.BankLedger.Domain.Transactions.Events;

namespace HappyGrey.BankLedger.UnitTests.Domain;

public class TransactionTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly AccountId Customer = AccountId.New();
    private static readonly AccountId Suspense = SystemSuspenseAccountIds.For(Currency.Usd);

    [Fact]
    public void Deposit_ProducesBalancedEntries_DebitSuspense_CreditCustomer()
    {
        var amount = new Money(100m, Currency.Usd);

        var transaction = Transaction.Deposit(Customer, Suspense, amount, Now);

        transaction.Type.Should().Be(TransactionType.Deposit);
        transaction.Entries.Should().HaveCount(2);
        transaction.Entries.Should().ContainSingle(e => e.AccountId == Suspense && e.Direction == JournalDirection.Debit && e.Amount == amount);
        transaction.Entries.Should().ContainSingle(e => e.AccountId == Customer && e.Direction == JournalDirection.Credit && e.Amount == amount);
    }

    [Fact]
    public void Deposit_RaisesTransactionPostedAndFundsDepositedEvents()
    {
        var amount = new Money(50m, Currency.Usd);

        var transaction = Transaction.Deposit(Customer, Suspense, amount, Now);

        transaction.DomainEvents.Should().ContainSingle(e => e is TransactionPosted);
        transaction.DomainEvents.Should().ContainSingle(e => e is FundsDeposited);
    }

    [Fact]
    public void Withdraw_ProducesBalancedEntries_DebitCustomer_CreditSuspense()
    {
        var amount = new Money(30m, Currency.Usd);

        var transaction = Transaction.Withdraw(Customer, Suspense, amount, Now);

        transaction.Type.Should().Be(TransactionType.Withdrawal);
        transaction.Entries.Should().ContainSingle(e => e.AccountId == Customer && e.Direction == JournalDirection.Debit);
        transaction.Entries.Should().ContainSingle(e => e.AccountId == Suspense && e.Direction == JournalDirection.Credit);
    }

    [Fact]
    public void Transfer_WithSameCurrency_ProducesDebitSourceCreditDestination()
    {
        var source = AccountId.New();
        var destination = AccountId.New();
        var amount = new Money(25m, Currency.Eur);

        var transaction = Transaction.Transfer(source, Currency.Eur, destination, Currency.Eur, amount, Now);

        transaction.Type.Should().Be(TransactionType.Transfer);
        transaction.Entries.Should().ContainSingle(e => e.AccountId == source && e.Direction == JournalDirection.Debit);
        transaction.Entries.Should().ContainSingle(e => e.AccountId == destination && e.Direction == JournalDirection.Credit);
    }

    [Fact]
    public void Transfer_WithDifferentCurrencies_ThrowsCurrencyMismatchException()
    {
        var source = AccountId.New();
        var destination = AccountId.New();
        var amount = new Money(25m, Currency.Usd);

        var act = () => Transaction.Transfer(source, Currency.Usd, destination, Currency.Eur, amount, Now);

        act.Should().Throw<CurrencyMismatchException>();
    }

    [Fact]
    public void Reverse_MirrorsEntriesWithOppositeDirection_AndReferencesOriginal()
    {
        var amount = new Money(70m, Currency.Usd);
        var original = Transaction.Deposit(Customer, Suspense, amount, Now);

        var reversal = Transaction.Reverse(original, Now.AddMinutes(1));

        reversal.Type.Should().Be(TransactionType.Reversal);
        reversal.ReversalOfTransactionId.Should().Be(original.Id);
        reversal.Entries.Should().ContainSingle(e => e.AccountId == Suspense && e.Direction == JournalDirection.Credit);
        reversal.Entries.Should().ContainSingle(e => e.AccountId == Customer && e.Direction == JournalDirection.Debit);
    }

    [Fact]
    public void Reverse_DoesNotMutateTheOriginalTransaction()
    {
        var amount = new Money(70m, Currency.Usd);
        var original = Transaction.Deposit(Customer, Suspense, amount, Now);
        var originalEntryCount = original.Entries.Count;
        var originalType = original.Type;

        Transaction.Reverse(original, Now.AddMinutes(1));

        original.Type.Should().Be(originalType);
        original.Entries.Should().HaveCount(originalEntryCount);
    }

    [Fact]
    public void Reverse_ReversalOfAReversal_ThrowsTransactionAlreadyReversedException()
    {
        var amount = new Money(10m, Currency.Usd);
        var original = Transaction.Deposit(Customer, Suspense, amount, Now);
        var reversal = Transaction.Reverse(original, Now.AddMinutes(1));

        var act = () => Transaction.Reverse(reversal, Now.AddMinutes(2));

        act.Should().Throw<TransactionAlreadyReversedException>();
    }

    [Fact]
    public void JournalEntry_WithNonPositiveAmount_ThrowsArgumentOutOfRangeException()
    {
        var act = () => JournalEntry.Debit(TransactionId.New(), Customer, new Money(0m, Currency.Usd), Now);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }
}
