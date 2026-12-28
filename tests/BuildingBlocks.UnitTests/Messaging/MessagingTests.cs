using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;

namespace Origin.BuildingBlocks.UnitTests.Messaging;

public sealed class MessagingTests
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task SendsCommandsAndQueriesToTheirHandlersInTheCurrentScope()
    {
        await using var provider = CreateProvider();
        await using var first = provider.CreateAsyncScope();
        await using var second = provider.CreateAsyncScope();

        var firstId = await first.ServiceProvider.GetRequiredService<ISender>().Send(new Query(), CancellationToken);
        var secondId = await second.ServiceProvider.GetRequiredService<ISender>().Send(new Query(), CancellationToken);
        var command = await first.ServiceProvider.GetRequiredService<ISender>().Send(new Command("valid", new Detail("x")), CancellationToken);

        Assert.Equal(first.ServiceProvider.GetRequiredService<ScopeState>().Id, firstId);
        Assert.NotEqual(firstId, secondId);
        Assert.True(command.TryGetValue(out var name));
        Assert.Equal("valid", name);
    }

    [Fact]
    public void ValidationMessagesNeverRepeatSubmittedValues()
    {
        new ServiceCollection().AddMessaging(typeof(MessagingTests).Assembly);
        var validator = new InlineValidator<Detail>();
        validator.RuleFor(detail => detail.FirstLine).InclusiveBetween("a", "b");
        validator.RuleFor(detail => detail.FirstLine).NotEqual(detail => detail.FirstLine);
        validator.RuleFor(detail => detail.FirstLine).Null().WithMessage("Unexpected '{PropertyValue}'");
        validator.RuleFor(detail => detail.FirstLine).MaximumLength(1).WithMessage("Use one character");

        var messages = validator.Validate(new Detail("marker-value")).Errors.Select(failure => failure.ErrorMessage);

        Assert.Equal(["The value is not valid", "The value is not valid", "The value is not valid", "Use one character"], messages);
    }

    [Fact]
    public async Task ValidationRunsBeforeTheHandlerAndReportsCamelCasePaths()
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();

        var result = await scope.ServiceProvider.GetRequiredService<ISender>()
            .Send(new Command("", new Detail("")), CancellationToken);

        Assert.Equal(["name", "detail.firstLine"], result.Errors.Select(error => error.Field));
        Assert.All(result.Errors, error => Assert.Equal(ErrorType.Validation, error.Type));
        Assert.Equal("name_required", result.Errors[0].Code);
        Assert.Equal(0, scope.ServiceProvider.GetRequiredService<ScopeState>().CommandCalls);
    }

    private static ServiceProvider CreateProvider()
    {
        var services = new ServiceCollection()
            .AddScoped<ScopeState>()
            .AddMessaging(typeof(MessagingTests).Assembly);
        return services.BuildServiceProvider(validateScopes: true);
    }

    public sealed record Query : IQuery<Guid>;

    public sealed record Command(string Name, Detail Detail) : ICommand<Result<string>>;

    public sealed record Detail(string FirstLine);

    public sealed class ScopeState
    {
        public Guid Id { get; } = Guid.NewGuid();
        public int CommandCalls { get; set; }
    }

    public sealed class QueryHandler(ScopeState state) : IQueryHandler<Query, Guid>
    {
        public Task<Guid> Handle(Query request, CancellationToken cancellationToken) => Task.FromResult(state.Id);
    }

    public sealed class CommandHandler(ScopeState state) : ICommandHandler<Command, Result<string>>
    {
        public Task<Result<string>> Handle(Command request, CancellationToken cancellationToken)
        {
            state.CommandCalls++;
            return Task.FromResult(Result<string>.Success(request.Name));
        }
    }

    public sealed class CommandValidator : AbstractValidator<Command>
    {
        public CommandValidator()
        {
            RuleFor(command => command.Name).NotEmpty().WithErrorCode("name_required");
            RuleFor(command => command.Detail.FirstLine).NotEmpty();
        }
    }
}
