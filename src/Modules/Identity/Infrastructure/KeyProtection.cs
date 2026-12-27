using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Origin.Modules.Identity.Infrastructure.Persistence;

namespace Origin.Modules.Identity.Infrastructure;

/// <summary>The keys that protect cookies and authenticator secrets. All API instances share them.</summary>
internal static class KeyProtection
{
    private const string CertificatePath = "DataProtection:CertificatePath";
    private const string CertificatePassword = "DataProtection:CertificatePassword";

    public static void AddKeyProtection(this IHostApplicationBuilder builder)
    {
        var keys = builder.Services.AddDataProtection()
            .SetApplicationName("Origin")
            .PersistKeysToDbContext<IdentityDbContext>();

        var path = builder.Configuration[CertificatePath];
        if (!string.IsNullOrEmpty(path))
        {
            var certificate = X509CertificateLoader.LoadPkcs12FromFile(path, builder.Configuration[CertificatePassword]);
            keys.ProtectKeysWithCertificate(certificate).UnprotectKeysWithAnyCertificate(certificate);
        }
        else if (!builder.Environment.IsDevelopment())
        {
            builder.Services.AddHostedService<RefuseUnencryptedKeys>();
        }
    }

    /// <summary>
    /// Stops a started host before any service runs, so no unencrypted key is written. The server command
    /// does not start its host and creates no key, so it needs no certificate.
    /// </summary>
    private sealed class RefuseUnencryptedKeys : IHostedLifecycleService
    {
        public Task StartingAsync(CancellationToken cancellationToken) => throw new InvalidOperationException(
            $"Outside Development, '{CertificatePath}' must name a certificate that encrypts the Data Protection keys.");

        public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task StartedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task StoppingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
