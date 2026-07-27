using FluentAssertions;
using HappyGrey.BankLedger.Application.Transactions.Commands.DepositFunds;
using HappyGrey.BankLedger.Domain.Accounts;
using HappyGrey.BankLedger.Domain.Common;

namespace HappyGrey.BankLedger.UnitTests.Application.Validators;

public class DepositFundsCommandValidatorTests
{
    private readonly DepositFundsCommandValidator _validator = new();

    [Fact]
    public void Validate_WithValidCommand_Succeeds()
    {
        var command = new DepositFundsCommand(AccountId.New(), 100m, Currency.Usd, "key-1");

        var result = _validator.Validate(command);

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void Validate_WithNonPositiveAmount_Fails(decimal amount)
    {
        var command = new DepositFundsCommand(AccountId.New(), amount, Currency.Usd, "key-1");

        var result = _validator.Validate(command);

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void Validate_WithEmptyIdempotencyKey_Fails()
    {
        var command = new DepositFundsCommand(AccountId.New(), 100m, Currency.Usd, string.Empty);

        var result = _validator.Validate(command);

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void Validate_WithEmptyAccountId_Fails()
    {
        var command = new DepositFundsCommand(default, 100m, Currency.Usd, "key-1");

        var result = _validator.Validate(command);

        result.IsValid.Should().BeFalse();
    }
}
