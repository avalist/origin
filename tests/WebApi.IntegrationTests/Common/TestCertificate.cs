using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Origin.WebApi.IntegrationTests.Common;

/// <summary>A throwaway certificate, for hosts that run outside Development.</summary>
internal sealed class TestCertificate : IDisposable
{
    public TestCertificate()
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest("CN=origin-tests", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        Password = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"origin-{Guid.NewGuid():N}.pfx");
        File.WriteAllBytes(Path, certificate.Export(X509ContentType.Pfx, Password));
    }

    public string Path { get; }

    public string Password { get; }

    public void Dispose() => File.Delete(Path);
}
