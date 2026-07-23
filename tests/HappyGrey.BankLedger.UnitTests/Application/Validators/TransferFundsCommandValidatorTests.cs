using FluentAssertions;
using HappyGrey.BankLedger.Application.Transactions.Commands.TransferFunds;
using HappyGrey.BankLedger.Domain.Accounts;
using HappyGrey.BankLedger.Domain.Common;

namespace HappyGrey.BankLedger.UnitTests.Application.Validators;

public class TransferFundsCommandValidatorTests
{
    private readonly TransferFundsCommandValidator _validator = new();

    [Fact]
    public void Validate_WithValidCommand_Succeeds()
    {
        var command = new TransferFundsCommand(AccountId.New(), AccountId.New(), 50m, Currency.Usd, "key-1");

        var result = _validator.Validate(command);

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithSameSourceAndDestination_Fails()
    {
        var account = AccountId.New();
        var command = new TransferFundsCommand(account, account, 50m, Currency.Usd, "key-1");

        var result = _validator.Validate(command);

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void Validate_WithNonPositiveAmount_Fails()
    {
        var command = new TransferFundsCommand(AccountId.New(), AccountId.New(), 0m, Currency.Usd, "key-1");

        var result = _validator.Validate(command);

        result.IsValid.Should().BeFalse();
    }
}
