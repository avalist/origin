using System.Text.RegularExpressions;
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
        await using var api = new AdminApi(Database.App);
        var first = await api.AddAsync(Email);
        await EnrollAsync();

        var (exitCode, output, errors) = await RunAsync("reset");

        Assert.True(exitCode == 0, errors);
        var second = SetupCodePattern().Match(output).Value;
        Assert.NotEmpty(second);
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
        await using var api = new AdminApi(Database.App);
        await api.AddAsync(Email);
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

    [Fact]
    public async Task AnUnknownOperatorIsRefused()
    {
        var (exitCode, _, errors) = await RunAsync("reset");

        Assert.Equal(1, exitCode);
        Assert.Contains("operator.not_found", errors, StringComparison.Ordinal);
        Assert.Empty(await ActionsAsync());
    }

    [Fact]
    public async Task AShortReasonIsRejected()
    {
        var (exitCode, _, errors) = await CliProcess.RunAsync(Database.App, CancellationToken,
            "revoke", "--email", Email, "--by", By, "--reason", "too short");

        Assert.Equal(1, exitCode);
        Assert.Contains("operator.invalid_reason", errors, StringComparison.Ordinal);
        await AssertNothingWasWrittenAsync();
    }

    [Fact]
    public async Task AnInvalidEmailIsRejected()
    {
        var (exitCode, _, errors) = await CliProcess.RunAsync(Database.App, CancellationToken,
            "add", "--email", "not-an-email", "--by", By, "--reason", Reason);

        Assert.Equal(1, exitCode);
        Assert.Contains("operator.invalid_email", errors, StringComparison.Ordinal);
        await AssertNothingWasWrittenAsync();
    }

    [GeneratedRegex(@"\b[0-9a-f]{32}\b")]
    private static partial Regex SetupCodePattern();

    private Task<(int ExitCode, string Output, string Errors)> RunAsync(string verb) =>
        CliProcess.RunAsync(Database.App, CancellationToken, verb, "--email", Email, "--by", By, "--reason", Reason);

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
