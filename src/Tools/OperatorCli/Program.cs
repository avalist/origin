using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Persistence;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Identity;
using Origin.OperatorCli;

if (Arguments.Parse(args) is not var (verb, command))
{
    await Console.Error.WriteLineAsync(Arguments.Usage);
    return 2;
}

try
{
    // The arguments are not given to the host, so none of them can become configuration.
    var builder = Host.CreateApplicationBuilder();
    builder.Logging.ClearProviders();
    builder.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
    builder.Logging.SetMinimumLevel(LogLevel.Warning);
    builder.Logging.HideDatabaseErrorMessages();
    // The module also registers the API's sign-in services, which need a web host. This command never resolves
    // them, so the check of every registration that Development turns on is off.
    builder.ConfigureContainer(new DefaultServiceProviderFactory(
        new ServiceProviderOptions { ValidateScopes = true }));
    var identity = new IdentityModule();
    identity.Register(builder);
    builder.Services.AddMessaging(identity.Assembly);

    // The host is built but never started: the command needs its services and nothing that runs in the background.
    using var host = builder.Build();
    await using var scope = host.Services.CreateAsyncScope();
    var operators = scope.ServiceProvider.GetRequiredService<IOperatorAdministration>();

    if (verb == Verb.Revoke)
        return await operators.RevokeAsync(command, CancellationToken.None) switch
        {
            Result.Ok => Done("Operator revoked."),
            Result.Fail fail => Refused(fail.Errors),
            null => throw new InvalidOperationException("The command returned no result.")
        };

    var result = verb == Verb.Add
        ? await operators.AddAsync(command, CancellationToken.None)
        : await operators.ResetAsync(command, CancellationToken.None);

    return result.Match(
        issued => Done(
            $"Setup code, shown once and valid until {issued.ExpiresAt:u}:{Environment.NewLine}{issued.Code}"),
        Refused);
}
catch (Exception exception)
{
    // The message is not printed, because database and parsing errors can repeat what was submitted.
    var sqlState = (exception as PostgresException ?? exception.InnerException as PostgresException)?.SqlState;
    await Console.Error.WriteLineAsync(
        $"The command failed and changed nothing: {exception.GetType().Name}{(sqlState is null ? "" : $" (SQLSTATE {sqlState})")}.");
    return 1;
}

static int Done(string message)
{
    Console.Out.WriteLine(message);
    return 0;
}

static int Refused(IReadOnlyList<Error> errors)
{
    foreach (var error in errors)
        Console.Error.WriteLine($"{error.Code}: {error.Message}");

    return 1;
}
