using FluentAssertions;
using HappyGrey.BankLedger.Application.Transactions.Queries.GetTransactionHistory;
using HappyGrey.BankLedger.Domain.Accounts;

namespace HappyGrey.BankLedger.UnitTests.Application.Validators;

public class GetTransactionHistoryQueryValidatorTests
{
    private readonly GetTransactionHistoryQueryValidator _validator = new();

    private static GetTransactionHistoryQuery ValidQuery() => new(
        AccountId.New(),
        Page: 1,
        PageSize: 50,
        TypeFilter: null,
        FromDate: null,
        ToDate: null,
        SortBy: TransactionHistorySortBy.CreatedAt,
        SortDirection: SortDirection.Descending);

    [Fact]
    public void Validate_WithValidQuery_Succeeds()
    {
        var result = _validator.Validate(ValidQuery());

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithPageLessThanOne_Fails()
    {
        var query = ValidQuery() with { Page = 0 };

        var result = _validator.Validate(query);

        result.IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(201)]
    public void Validate_WithPageSizeOutOfBounds_Fails(int pageSize)
    {
        var query = ValidQuery() with { PageSize = pageSize };

        var result = _validator.Validate(query);

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void Validate_WithFromDateAfterToDate_Fails()
    {
        var query = ValidQuery() with { FromDate = DateTimeOffset.UtcNow, ToDate = DateTimeOffset.UtcNow.AddDays(-1) };

        var result = _validator.Validate(query);

        result.IsValid.Should().BeFalse();
    }
}
