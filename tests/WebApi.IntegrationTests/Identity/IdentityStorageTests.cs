using Microsoft.AspNetCore.Identity;
using Origin.Modules.Identity.Infrastructure;
using Origin.WebApi.IntegrationTests.Common;

namespace Origin.WebApi.IntegrationTests.Identity;

public sealed class IdentityStorageTests(DatabaseFixture database) : DatabaseTest(database)
{
    [Fact]
    public async Task PasswordsAreHashedAndAuthenticatorSecretsEncrypted()
    {
        const string password = "Correct-horse-battery-1";
        using var services = new IdentityServices(Database.App);
        var account = await CreateAsync(services);
        Assert.True((await services.Accounts.AddPasswordAsync(account, password)).Succeeded);
        Assert.True((await services.Accounts.ResetAuthenticatorKeyAsync(account)).Succeeded);

        var key = await services.Accounts.GetAuthenticatorKeyAsync(account);

        Assert.NotNull(key);
        var stored = Assert.Single(await DatabaseFixture.QueryAsync(Database.App, "SELECT value FROM identity.user_tokens"));
        Assert.DoesNotContain(key, stored, StringComparison.Ordinal);
        foreach (var table in (string[])["users", "user_tokens", "data_protection_keys"])
        {
            Assert.Empty(await DatabaseFixture.QueryAsync(Database.App,
                $"SELECT 'found' FROM identity.{table} t WHERE strpos(t::text, '{password}') > 0 OR strpos(t::text, '{key}') > 0"));
        }

        // A second instance shares the keys, so it can read the same secret.
        using var other = new IdentityServices(Database.App);
        var reloaded = await other.Accounts.FindByIdAsync(account.Id.ToString());
        Assert.Equal(key, await other.Accounts.GetAuthenticatorKeyAsync(reloaded!));
    }

    [Fact]
    public async Task SavingAnOlderCopyDoesNotUndoAttemptsOrCodeUse()
    {
        using var services = new IdentityServices(Database.App);
        var account = await CreateAsync(services);
        await DatabaseFixture.ExecuteAsync(Database.App, """
            UPDATE identity.users
            SET access_failed_count = 3, lockout_end = now() + interval '15 minutes', last_authenticator_step = 99
            """);

        Assert.True((await services.Accounts.UpdateSecurityStampAsync(account)).Succeeded);

        Assert.Equal(["3 99 true"], await DatabaseFixture.QueryAsync(Database.App, """
            SELECT concat_ws(' ', access_failed_count, last_authenticator_step, (lockout_end IS NOT NULL)::text)
            FROM identity.users
            """));
    }

    private static async Task<Account> CreateAsync(IdentityServices services)
    {
        var account = new Account { UserName = "o'brien@example.test", Email = "o'brien@example.test" };
        var created = await services.Accounts.CreateAsync(account);
        Assert.True(created.Succeeded, string.Join(", ", created.Errors.Select(error => error.Code)));
        return account;
    }
}
