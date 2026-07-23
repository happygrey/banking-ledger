using FluentAssertions;
using HappyGrey.BankLedger.Domain.Accounts;
using HappyGrey.BankLedger.Domain.Common;
using HappyGrey.BankLedger.Domain.Exceptions;

namespace HappyGrey.BankLedger.UnitTests.Domain;

public class AccountTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void CreateCustomer_StartsActiveWithZeroVersionAndNoNegativeBalance()
    {
        var account = Account.CreateCustomer(Currency.Usd, Now);

        account.Status.Should().Be(AccountStatus.Active);
        account.Type.Should().Be(AccountType.Customer);
        account.AllowNegativeBalance.Should().BeFalse();
        account.Version.Should().Be(0);
    }

    [Fact]
    public void CreateSystemSuspense_AllowsNegativeBalanceAndUsesDeterministicId()
    {
        var account = Account.CreateSystemSuspense(Currency.Eur, Now);

        account.AllowNegativeBalance.Should().BeTrue();
        account.Type.Should().Be(AccountType.SystemSuspense);
        account.Id.Should().Be(SystemSuspenseAccountIds.For(Currency.Eur));
    }

    [Fact]
    public void Freeze_SetsStatusToFrozenAndIncrementsVersion()
    {
        var account = Account.CreateCustomer(Currency.Usd, Now);

        account.Freeze();

        account.Status.Should().Be(AccountStatus.Frozen);
        account.Version.Should().Be(1);
    }

    [Fact]
    public void Freeze_WhenAlreadyDisabled_ThrowsAccountNotActiveException()
    {
        var account = Account.CreateCustomer(Currency.Usd, Now);
        account.Disable();

        var act = account.Freeze;

        act.Should().Throw<AccountNotActiveException>();
    }

    [Fact]
    public void Disable_SetsStatusToDisabledAndIncrementsVersion()
    {
        var account = Account.CreateCustomer(Currency.Usd, Now);

        account.Disable();

        account.Status.Should().Be(AccountStatus.Disabled);
        account.Version.Should().Be(1);
    }

    [Fact]
    public void Disable_WhenAlreadyDisabled_IsANoOp()
    {
        var account = Account.CreateCustomer(Currency.Usd, Now);
        account.Disable();

        account.Disable();

        account.Version.Should().Be(1);
    }

    [Theory]
    [InlineData(AccountStatus.Active, false)]
    [InlineData(AccountStatus.Frozen, false)]
    [InlineData(AccountStatus.Disabled, true)]
    public void EnsureCanBeCredited_RejectsOnlyDisabled(AccountStatus status, bool shouldThrow)
    {
        var account = Account.CreateCustomer(Currency.Usd, Now);
        MoveToStatus(account, status);

        var act = account.EnsureCanBeCredited;

        if (shouldThrow)
            act.Should().Throw<AccountNotActiveException>();
        else
            act.Should().NotThrow();
    }

    [Theory]
    [InlineData(AccountStatus.Active, false)]
    [InlineData(AccountStatus.Frozen, true)]
    [InlineData(AccountStatus.Disabled, true)]
    public void EnsureCanBeDebited_RejectsFrozenOrDisabled(AccountStatus status, bool shouldThrow)
    {
        var account = Account.CreateCustomer(Currency.Usd, Now);
        MoveToStatus(account, status);

        var act = account.EnsureCanBeDebited;

        if (shouldThrow)
            act.Should().Throw<AccountNotActiveException>();
        else
            act.Should().NotThrow();
    }

    private static void MoveToStatus(Account account, AccountStatus status)
    {
        switch (status)
        {
            case AccountStatus.Active:
                return;
            case AccountStatus.Frozen:
                account.Freeze();
                return;
            case AccountStatus.Disabled:
                account.Disable();
                return;
        }
    }
}
