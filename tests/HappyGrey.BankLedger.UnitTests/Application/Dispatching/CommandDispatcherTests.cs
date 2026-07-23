using FluentAssertions;
using FluentValidation;
using HappyGrey.BankLedger.Application.Abstractions;
using HappyGrey.BankLedger.Application.Dispatching;
using HappyGrey.BankLedger.Application.Persistence;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;

namespace HappyGrey.BankLedger.UnitTests.Application.Dispatching;

public class CommandDispatcherTests
{
    private sealed record TestCommand(string Value) : ICommand<string>;

    private sealed class TestCommandHandler : ICommandHandler<TestCommand, string>
    {
        public Task<string> HandleAsync(TestCommand command, CancellationToken cancellationToken) =>
            Task.FromResult(command.Value);
    }

    private sealed class TestCommandValidator : AbstractValidator<TestCommand>
    {
        public TestCommandValidator() => RuleFor(x => x.Value).NotEmpty();
    }

    private static ICommandDispatcher CreateDispatcher(out IApplicationDbContext dbContext)
    {
        var services = new ServiceCollection();
        services.AddScoped<ICommandHandler<TestCommand, string>, TestCommandHandler>();
        services.AddScoped<IValidator<TestCommand>, TestCommandValidator>();
        var provider = services.BuildServiceProvider();

        dbContext = Substitute.For<IApplicationDbContext>();
        var clock = Substitute.For<IDateTimeProvider>();

        return new CommandDispatcher(provider, dbContext, clock);
    }

    [Fact]
    public async Task DispatchAsync_WithValidNonIdempotentCommand_InvokesHandlerAndReturnsResult()
    {
        var dispatcher = CreateDispatcher(out _);

        var result = await dispatcher.DispatchAsync(new TestCommand("hello"), CancellationToken.None);

        result.Should().Be("hello");
    }

    [Fact]
    public async Task DispatchAsync_WithInvalidCommand_ThrowsValidationExceptionAndNeverInvokesHandler()
    {
        var dispatcher = CreateDispatcher(out var dbContext);

        var act = async () => await dispatcher.DispatchAsync(new TestCommand(string.Empty), CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
        await dbContext.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);
    }

    [Fact]
    public async Task DispatchAsync_ForNonIdempotentCommand_NeverTouchesIdempotencyKeys()
    {
        var dispatcher = CreateDispatcher(out var dbContext);

        await dispatcher.DispatchAsync(new TestCommand("hello"), CancellationToken.None);

        _ = dbContext.DidNotReceive().IdempotencyKeys;
    }
}
