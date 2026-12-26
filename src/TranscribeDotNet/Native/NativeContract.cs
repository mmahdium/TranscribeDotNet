using System.Text.Json;

namespace TranscribeDotNet.Native;

internal static class NativeContract
{
    // Must match the transcribe.cpp ABI this binding was generated against.
    internal const string ExpectedVersion = "0.6.0";
    internal const string ExpectedHeaderHash = "bbf5386cbd965136";

    public static void ValidateArtifactDir(string dir)
    {
        var contractPath = Path.Combine(dir, "contract.json");
        if (!File.Exists(contractPath))
            return; // No contract file (custom build); version is still checked after load when possible.

        ValidateContractFile(contractPath);
    }

    public static void ValidateLibraryPath(string libraryPath)
    {
        var dir = Path.GetDirectoryName(Path.GetFullPath(libraryPath));
        if (string.IsNullOrEmpty(dir)) return;
        ValidateArtifactDir(dir);
    }

    internal static void ValidateContractFile(string contractPath)
    {
        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(File.ReadAllText(contractPath));
        }
        catch (JsonException ex)
        {
            throw new DllNotFoundException($"Native contract '{contractPath}' is not valid JSON: {ex.Message}");
        }

        using (doc)
        {
            var root = doc.RootElement;

            if (!root.TryGetProperty("version", out var versionEl) || versionEl.ValueKind != JsonValueKind.String)
                throw new DllNotFoundException($"Native contract '{contractPath}' is missing required 'version'.");
            var version = versionEl.GetString();
            if (!string.Equals(NormalizeVersion(version), NormalizeVersion(ExpectedVersion), StringComparison.Ordinal))
                throw new DllNotFoundException($"Native contract version mismatch in '{contractPath}': expected {ExpectedVersion}, found '{version}'.");

            if (!root.TryGetProperty("header_hash", out var hashEl) || hashEl.ValueKind != JsonValueKind.String)
                throw new DllNotFoundException($"Native contract '{contractPath}' is missing required 'header_hash'.");
            var hash = hashEl.GetString();
            if (!string.Equals(hash, ExpectedHeaderHash, StringComparison.OrdinalIgnoreCase))
                throw new DllNotFoundException($"Native contract header_hash mismatch in '{contractPath}': expected {ExpectedHeaderHash}, found '{hash}'. This binding was generated for a different transcribe.cpp ABI.");
        }
    }

    internal static string NormalizeVersion(string? version)
    {
        if (string.IsNullOrWhiteSpace(version)) return string.Empty;
        var v = version.Trim();
        // pre-1.0: exact base version match (strip packaging suffix like .post3 / -dev)
        var cut = v.Length;
        foreach (var sep in new[] { '+', '-' })
        {
            var i = v.IndexOf(sep, StringComparison.Ordinal);
            if (i >= 0 && i < cut) cut = i;
        }
        var basePart = v[..cut];
        // also strip ".postN" style suffix
        var post = basePart.IndexOf(".post", StringComparison.OrdinalIgnoreCase);
        if (post >= 0) basePart = basePart[..post];
        return basePart;
    }
}
