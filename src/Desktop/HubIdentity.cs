using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

internal static class HubIdentity
{
    public static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LumaPC", "Hub");
    public static string Fingerprint(byte[] bytes)
    {
        using (var h = SHA256.Create())
            return BitConverter.ToString(h.ComputeHash(bytes)).Replace("-", "");
    }

    public static string Token()
    {
        byte[] data = new byte[32];
        using (var rng = RandomNumberGenerator.Create())
            rng.GetBytes(data);
        return Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    public static string Hash(string value)
    {
        return Fingerprint(Encoding.UTF8.GetBytes(value));
    }

    public static string PublicPath(string dir, IPAddress ip)
    {
        return Path.Combine(dir, "Luma-" + ip + ".crt");
    }

    public static X509Certificate2 Get(string dir, IPAddress ip)
    {
        Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, "server-" + ip + ".bin");
        string pub = PublicPath(dir, ip);
        if (File.Exists(path) && File.Exists(pub))
        {
            byte[] raw = ProtectedData.Unprotect(File.ReadAllBytes(path), null, DataProtectionScope.CurrentUser);
            try
            {
                var saved = new X509Certificate2(raw, "", X509KeyStorageFlags.UserKeySet);
                if (saved.NotAfter > DateTime.Now.AddDays(1) && saved.HasPrivateKey)
                    return saved;
                saved.Dispose();
            }
            finally
            {
                Array.Clear(raw, 0, raw.Length);
            }
        }

        // One-use issuer. Only the leaf key survives this scope, protected by Windows DPAPI.
        using (var caKey = new RSACng(2048))
        using (var leafKey = new RSACng(2048))
        {
            DateTimeOffset from = DateTimeOffset.UtcNow.AddMinutes(-15);
            var ca = new CertificateRequest("CN=Luma Hub " + ip + " " + Guid.NewGuid().ToString("N").Substring(0, 8), caKey, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            ca.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, true, 0, true));
            ca.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign, true));
            ca.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(ca.PublicKey, false));
            using (var issuer = ca.CreateSelfSigned(from, from.AddDays(366)))
            {
                var req = new CertificateRequest("CN=" + ip, leafKey, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
                var san = new SubjectAlternativeNameBuilder();
                san.AddIpAddress(ip);
                req.CertificateExtensions.Add(san.Build());
                req.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
                req.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment, true));
                req.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(new OidCollection { new Oid("1.3.6.1.5.5.7.3.1") }, false));
                using (var signed = req.Create(issuer, from, from.AddDays(365), Guid.NewGuid().ToByteArray()))
                using (var server = signed.CopyWithPrivateKey(leafKey))
                {
                    byte[] raw = server.Export(X509ContentType.Pfx, "");
                    try
                    {
                        File.WriteAllBytes(path, ProtectedData.Protect(raw, null, DataProtectionScope.CurrentUser));
                        File.WriteAllBytes(pub, issuer.Export(X509ContentType.Cert));
                        return new X509Certificate2(raw, "", X509KeyStorageFlags.UserKeySet);
                    }
                    finally
                    {
                        Array.Clear(raw, 0, raw.Length);
                    }
                }
            }
        }
    }
}
