extern alias WebApi;

using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Origin.WebApi.IntegrationTests.Common;

namespace Origin.WebApi.IntegrationTests.Identity;

public sealed class KeyProtectionTests(DatabaseFixture database) : DatabaseTest(database)
{
    private const string StoredKeys = "SELECT xml FROM identity.data_protection_keys";

    [Fact]
    public async Task ApiDoesNotStartOutsideDevelopmentWithoutACertificate()
    {
        await using var factory = CreateFactory(Environments.Production, certificate: null);

        var exception = Assert.ThrowsAny<Exception>(() => factory.CreateClient());

        Assert.Contains("DataProtection:CertificatePath", exception.ToString(), StringComparison.Ordinal);
        Assert.Empty(await DatabaseFixture.QueryAsync(Database.App, StoredKeys));
    }

    [Fact]
    public async Task ACertificateEncryptsTheStoredKeysAndAnotherInstanceReadsThem()
    {
        using var certificate = new TestCertificate();
        string secret;
        await using (var first = CreateFactory(Environments.Production, certificate))
            secret = Protector(first).Protect("shared");

        await using var second = CreateFactory(Environments.Production, certificate);

        Assert.Equal("shared", Protector(second).Unprotect(secret));
        var key = Assert.Single(await DatabaseFixture.QueryAsync(Database.App, StoredKeys));
        Assert.Contains("EncryptedData", key, StringComparison.Ordinal);
        Assert.DoesNotContain("unencrypted form", key, StringComparison.Ordinal);
    }

    [Fact]
    public async Task DevelopmentStartsWithoutACertificate()
    {
        await using var factory = CreateFactory(Environments.Development, certificate: null);

        var protector = Protector(factory);

        Assert.Equal("local", protector.Unprotect(protector.Protect("local")));
    }

    private static IDataProtector Protector(WebApplicationFactory<WebApi::Program> factory) =>
        factory.Services.GetRequiredService<IDataProtectionProvider>().CreateProtector("test");

    private WebApplicationFactory<WebApi::Program> CreateFactory(string environment, TestCertificate? certificate) =>
        new WebApplicationFactory<WebApi::Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment).UseSetting("ConnectionStrings:businessdb", Database.App);
            if (certificate is not null)
            {
                builder.UseSetting("DataProtection:CertificatePath", certificate.Path)
                    .UseSetting("DataProtection:CertificatePassword", certificate.Password);
            }
        });
}
