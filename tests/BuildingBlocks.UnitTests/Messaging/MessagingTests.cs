using System.Reflection;
using System.Reflection.Emit;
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
    public async Task MissingHandlerFailsOnSend()
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => sender.Send(new UnhandledQuery(), CancellationToken));

        Assert.Contains(nameof(UnhandledQuery), exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void DuplicateHandlersFailAtRegistration()
    {
        var services = new ServiceCollection().AddMessaging(typeof(MessagingTests).Assembly);
        var duplicate = AssemblyWithSubclassOf(typeof(QueryHandler));

        var exception = Assert.Throws<InvalidOperationException>(() => services.AddMessaging(duplicate));

        Assert.Contains(nameof(Query), exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ValidatorForAResponseThatCannotFailIsRejectedAtRegistration()
    {
        var invalid = AssemblyWithSubclassOf(typeof(AbstractValidator<Query>));

        var exception = Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddMessaging(invalid));

        Assert.Contains(nameof(Query), exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RepeatedScansRegisterEachContractOnce()
    {
        var assembly = typeof(MessagingTests).Assembly;
        await using var provider = CreateProvider(services => services.AddMessaging(assembly));
        await using var scope = provider.CreateAsyncScope();

        Assert.Single(scope.ServiceProvider.GetServices<IValidator<Command>>());
        Assert.Single(scope.ServiceProvider.GetServices<IRequestHandler<Query, Guid>>());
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

    [Fact]
    public async Task LaterBehaviorsRunInsideValidation()
    {
        await using var provider = CreateProvider(services =>
            services.AddTransient(typeof(IPipelineBehavior<,>), typeof(TraceBehavior<,>)));
        await using var scope = provider.CreateAsyncScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var state = scope.ServiceProvider.GetRequiredService<ScopeState>();

        await sender.Send(new Command("", new Detail("x")), CancellationToken);
        Assert.Empty(state.Trace);

        await sender.Send(new Command("valid", new Detail("x")), CancellationToken);
        Assert.Equal<string>(["before", "handler", "after"], state.Trace);
    }

    [Fact]
    public async Task PassesTheCancellationTokenToValidatorsAndHandlers()
    {
        using var source = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken);
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var state = scope.ServiceProvider.GetRequiredService<ScopeState>();

        await scope.ServiceProvider.GetRequiredService<ISender>().Send(new Command("valid", new Detail("x")), source.Token);

        Assert.Equal(source.Token, state.ValidatorToken);
        Assert.Equal(source.Token, state.HandlerToken);
    }

    private static ServiceProvider CreateProvider(Action<IServiceCollection>? configure = null)
    {
        var services = new ServiceCollection()
            .AddScoped<ScopeState>()
            .AddMessaging(typeof(MessagingTests).Assembly);
        configure?.Invoke(services);
        return services.BuildServiceProvider(validateScopes: true);
    }

    // The bad types live in their own assembly, so scanning this one stays valid.
    private static AssemblyBuilder AssemblyWithSubclassOf(Type parent)
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName($"Bad{Guid.NewGuid():N}"), AssemblyBuilderAccess.Run);
        var type = assembly.DefineDynamicModule("Main").DefineType("BadType", TypeAttributes.Public | TypeAttributes.Class, parent);
        var baseConstructor = parent.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Single();
        var parameters = baseConstructor.GetParameters().Select(parameter => parameter.ParameterType).ToArray();
        var body = type.DefineConstructor(MethodAttributes.Public, CallingConventions.Standard, parameters).GetILGenerator();
        body.Emit(OpCodes.Ldarg_0);
        for (var index = 1; index <= parameters.Length; index++)
            body.Emit(OpCodes.Ldarg, (short)index);
        body.Emit(OpCodes.Call, baseConstructor);
        body.Emit(OpCodes.Ret);
        type.CreateType();
        return assembly;
    }

    public sealed record Query : IQuery<Guid>;

    public sealed record UnhandledQuery : IQuery<Guid>;

    public sealed record Command(string Name, Detail Detail) : ICommand<Result<string>>;

    public sealed record Detail(string FirstLine);

    public sealed class ScopeState
    {
        public Guid Id { get; } = Guid.NewGuid();
        public List<string> Trace { get; } = [];
        public CancellationToken ValidatorToken { get; set; }
        public CancellationToken HandlerToken { get; set; }
        public int CommandCalls { get; set; }
    }

    public class QueryHandler(ScopeState state) : IQueryHandler<Query, Guid>
    {
        public Task<Guid> Handle(Query request, CancellationToken cancellationToken) => Task.FromResult(state.Id);
    }

    public sealed class CommandHandler(ScopeState state) : ICommandHandler<Command, Result<string>>
    {
        public Task<Result<string>> Handle(Command request, CancellationToken cancellationToken)
        {
            state.CommandCalls++;
            state.Trace.Add("handler");
            state.HandlerToken = cancellationToken;
            return Task.FromResult(Result<string>.Success(request.Name));
        }
    }

    public sealed class CommandValidator : AbstractValidator<Command>
    {
        public CommandValidator(ScopeState state)
        {
            RuleFor(command => command.Name).NotEmpty().WithErrorCode("name_required");
            RuleFor(command => command.Detail.FirstLine).MustAsync((line, token) =>
            {
                state.ValidatorToken = token;
                return Task.FromResult(line.Length > 0);
            });
        }
    }

    public sealed class TraceBehavior<TRequest, TResponse>(ScopeState state) : IPipelineBehavior<TRequest, TResponse>
        where TRequest : IRequest<TResponse>
    {
        public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        {
            state.Trace.Add("before");
            var response = await next();
            state.Trace.Add("after");
            return response;
        }
    }
}
