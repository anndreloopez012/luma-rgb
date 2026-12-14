using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

// Only applies to the copy managed by the installer. Read trusted expectations
// from the executable itself, never from a file inside the user's engine folder.
internal static class EngineManifest120
{
    static bool Linked(string path)
    {
        return (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0;
    }

    internal static bool Check(string directory)
    {
        try
        {
            if (Linked(directory)) return false;
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var sha = SHA256.Create())
            using (var stream = typeof(EngineManifest120).Assembly.GetManifestResourceStream("OpenRGB120.sha256"))
            {
                if (stream == null) return false;
                using (var reader = new StreamReader(stream))
                {
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        var match = Regex.Match(line, @"^([A-F0-9]{64})  ((?:[a-z]+\\)?[A-Za-z0-9_-]+(?:\.[0-9]+)?\.(?:exe|dll|bin))$");
                        if (!match.Success || !names.Add(match.Groups[2].Value)) return false;
                        string path = Path.Combine(directory, match.Groups[2].Value);
                        if (Linked(Path.GetDirectoryName(path)) || Linked(path)) return false;
                        using (var file = File.OpenRead(path))
                            if (BitConverter.ToString(sha.ComputeHash(file)).Replace("-", "") != match.Groups[1].Value) return false;
                    }
                }
            }
            return names.Count == 22 && names.Contains("OpenRGB.exe");
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
        catch (CryptographicException) { return false; }
        catch (System.Security.SecurityException) { return false; }
    }
}
