using System.Text.RegularExpressions;
using Npgsql;
using Origin.WebApi.IntegrationTests.Common;

namespace Origin.WebApi.IntegrationTests.Identity;

public sealed partial class OperatorCommandTests(DatabaseFixture database) : DatabaseTest(database)
{
    private const string Email = "operator@example.test";
    private const string By = "Test Admin";
    private const string Reason = "Ticket 42: first operator";

    [Fact]
    public async Task AddCreatesAnOperatorWithAHashedSetupCodeAndAnAuditRecord()
    {
        var (exitCode, output, errors) = await RunAsync("add");

        Assert.True(exitCode == 0, errors);
        var code = SetupCodePattern().Match(output).Value;
        Assert.NotEmpty(code);
        Assert.Single(Regex.Matches(output, code));
        Assert.DoesNotContain(code, errors, StringComparison.Ordinal);
        Assert.Equal([$"{Email} Operator no-password"], await QueryAsync("""
            SELECT u.email || ' ' || r.name || CASE WHEN u.password_hash IS NULL THEN ' no-password' ELSE ' password' END
            FROM identity.users u
            JOIN identity.user_roles ur ON ur.user_id = u.id
            JOIN identity.roles r ON r.id = ur.role_id
            """));
        Assert.Equal(["true true"], await QueryAsync($"""
            SELECT (code_hash = sha256(convert_to('{code}', 'UTF8')))::text || ' ' ||
                (expires_at BETWEEN now() + interval '29 minutes' AND now() + interval '31 minutes')::text
            FROM identity.setup_codes
            """));
        Assert.Equal([$"server_command {By} operator.added success {Reason} true 32"], await QueryAsync("""
            SELECT concat_ws(' ', actor_type, actor_id, action, outcome, reason,
                (target_id = (SELECT id::text FROM identity.users))::text, length(trace_id))
            FROM audit.records
            """));
        Assert.Empty(await QueryAsync($"SELECT id::text FROM audit.records WHERE strpos(records::text, '{code}') > 0"));
    }

    [Fact]
    public async Task TheCommandRunsInDevelopment()
    {
        var (exitCode, _, errors) = await CliProcess.RunInAsync(
            "Development", Database.App, CancellationToken, "add", "--email", Email, "--by", By, "--reason", Reason);

        Assert.True(exitCode == 0, errors);
    }

    [Fact]
    public async Task ResetRemovesEveryWayInAndIssuesANewCode()
    {
        var first = await AddAsync();
        await EnrollAsync();

        var (exitCode, output, errors) = await RunAsync("reset");

        Assert.True(exitCode == 0, errors);
        var second = SetupCodePattern().Match(output).Value;
        Assert.NotEqual(first, second);
        Assert.Equal(["no-password false 0 0 0 1 true"], await QueryAsync("""
            SELECT concat_ws(' ',
                CASE WHEN password_hash IS NULL THEN 'no-password' ELSE 'password' END,
                two_factor_enabled::text,
                access_failed_count,
                (SELECT count(*) FROM identity.user_tokens),
                (SELECT count(*) FROM identity.recovery_codes),
                (SELECT count(*) FROM identity.setup_codes),
                (SELECT bool_and(revoked_at IS NOT NULL) FROM identity.sessions)::text)
            FROM identity.users WHERE lockout_end IS NULL
            """));
        Assert.Equal(["operator.added", "operator.reset"], await ActionsAsync());
    }

    [Fact]
    public async Task RevokeEndsAccessAndCannotBeUndoneByAnotherCommand()
    {
        await AddAsync();
        await EnrollAsync();

        var (exitCode, _, errors) = await RunAsync("revoke");

        Assert.True(exitCode == 0, errors);
        Assert.Equal(["true true 0 0"], await QueryAsync("""
            SELECT concat_ws(' ',
                (revoked_at IS NOT NULL)::text,
                (SELECT bool_and(revoked_at IS NOT NULL) FROM identity.sessions)::text,
                (SELECT count(*) FROM identity.setup_codes),
                (SELECT count(*) FROM identity.recovery_codes))
            FROM identity.users
            """));
        foreach (var (verb, code) in new[]
                 {
                     ("add", "operator.already_exists"), ("reset", "operator.revoked"), ("revoke", "operator.revoked")
                 })
        {
            var (refusedExit, _, refusedErrors) = await RunAsync(verb);
            Assert.Equal(1, refusedExit);
            Assert.Contains(code, refusedErrors, StringComparison.Ordinal);
        }

        Assert.Equal(["operator.added", "operator.revoked"], await ActionsAsync());
    }

    [Theory]
    [InlineData("reset")]
    [InlineData("revoke")]
    public async Task AnUnknownOperatorIsRefused(string verb)
    {
        var (exitCode, _, errors) = await RunAsync(verb);

        Assert.Equal(1, exitCode);
        Assert.Contains("operator.not_found", errors, StringComparison.Ordinal);
        Assert.Empty(await ActionsAsync());
    }

    [Theory]
    [InlineData("add", "--email", Email, "--by", By)]
    [InlineData("add", "--email", Email, "--by", By, "--reason", "         ")]
    [InlineData("reset", "--email", Email, "--by", By)]
    [InlineData("revoke", "--email", Email, "--by", By, "--reason", "too short")]
    public async Task AMissingOrShortReasonIsRejected(params string[] arguments)
    {
        var (exitCode, _, errors) = await CliProcess.RunAsync(Database.App, CancellationToken, arguments);

        Assert.Equal(1, exitCode);
        Assert.Contains("operator.invalid_reason", errors, StringComparison.Ordinal);
        await AssertNothingWasWrittenAsync();
    }

    [Theory]
    [InlineData("operator.invalid_email", "--email", "not-an-email", "--by", By, "--reason", Reason)]
    [InlineData("operator.invalid_name", "--email", Email, "--reason", Reason)]
    public async Task InvalidInputIsRejected(string code, params string[] options)
    {
        var (exitCode, _, errors) = await CliProcess.RunAsync(Database.App, CancellationToken, ["add", .. options]);

        Assert.Equal(1, exitCode);
        Assert.Contains(code, errors, StringComparison.Ordinal);
        await AssertNothingWasWrittenAsync();
    }

    [Fact]
    public async Task AnUnknownFormPrintsUsage()
    {
        var (exitCode, _, errors) = await CliProcess.RunAsync(Database.App, CancellationToken, "remove", "--email", Email);

        Assert.Equal(2, exitCode);
        Assert.Contains("Usage:", errors, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TheAccountAndItsAuditRecordAreSavedTogether()
    {
        await DatabaseFixture.ExecuteAsync(Database.Migrator, "REVOKE INSERT ON audit.records FROM business_app");

        var (exitCode, output, errors) = await RunAsync("add");

        Assert.Equal(1, exitCode);
        Assert.DoesNotMatch(SetupCodePattern(), output);
        Assert.Contains("SQLSTATE 42501", errors, StringComparison.Ordinal);
        await AssertNothingWasWrittenAsync();
    }

    [Fact]
    public async Task ADatabaseFailurePrintsNoSubmittedValue()
    {
        // The database repeats the submitted email in its own error message.
        await DatabaseFixture.ExecuteAsync(Database.Migrator, """
            CREATE FUNCTION identity.refuse() RETURNS trigger LANGUAGE plpgsql AS
                $$ BEGIN RAISE EXCEPTION 'refused %', NEW.email; END $$;
            CREATE TRIGGER refuse BEFORE INSERT ON identity.users FOR EACH ROW EXECUTE FUNCTION identity.refuse()
            """);

        var (exitCode, output, errors) = await RunAsync("add");

        Assert.Equal(1, exitCode);
        Assert.Contains("SQLSTATE P0001", errors, StringComparison.Ordinal);
        foreach (var value in (string[])[Email, "OPERATOR@EXAMPLE.TEST", Reason, new NpgsqlConnectionStringBuilder(Database.App).Password!])
            Assert.DoesNotContain(value, output + errors, StringComparison.Ordinal);
    }

    [GeneratedRegex(@"\b[0-9a-f]{32}\b")]
    private static partial Regex SetupCodePattern();

    private Task<(int ExitCode, string Output, string Errors)> RunAsync(string verb) =>
        CliProcess.RunAsync(Database.App, CancellationToken, verb, "--email", Email, "--by", By, "--reason", Reason);

    private async Task<string> AddAsync()
    {
        var (exitCode, output, errors) = await RunAsync("add");
        Assert.True(exitCode == 0, errors);
        return SetupCodePattern().Match(output).Value;
    }

    /// <summary>Gives the operator what sign-in will later create, so that reset and revoke have it to remove.</summary>
    private async Task EnrollAsync()
    {
        using var services = new IdentityServices(Database.App);
        var account = await services.Accounts.FindByEmailAsync(Email);
        Assert.True((await services.Accounts.AddPasswordAsync(account!, "Correct-horse-battery-1")).Succeeded);
        Assert.True((await services.Accounts.ResetAuthenticatorKeyAsync(account!)).Succeeded);
        Assert.True((await services.Accounts.SetTwoFactorEnabledAsync(account!, true)).Succeeded);
        await DatabaseFixture.ExecuteAsync(Database.App, """
            UPDATE identity.users SET access_failed_count = 5, lockout_end = now() + interval '15 minutes';
            INSERT INTO identity.recovery_codes (id, account_id, code_hash)
                SELECT gen_random_uuid(), id, sha256('code') FROM identity.users;
            INSERT INTO identity.sessions (id, account_id, token_hash, stage, created_at, last_activity_at, expires_at)
                SELECT gen_random_uuid(), id, sha256('token'), 'Active', now(), now(), now() + interval '8 hours'
                FROM identity.users
            """);
    }

    private Task<IReadOnlyList<string>> QueryAsync(string sql) => DatabaseFixture.QueryAsync(Database.App, sql);

    private Task<IReadOnlyList<string>> ActionsAsync() => QueryAsync("SELECT action FROM audit.records ORDER BY id");

    private async Task AssertNothingWasWrittenAsync() => Assert.Equal(["0 0 0"], await QueryAsync("""
        SELECT concat_ws(' ', (SELECT count(*) FROM identity.users), (SELECT count(*) FROM identity.setup_codes),
            (SELECT count(*) FROM audit.records))
        """));
}
