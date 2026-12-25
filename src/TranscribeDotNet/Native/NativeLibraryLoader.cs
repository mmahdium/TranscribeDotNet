using System.Reflection;
using System.Runtime.InteropServices;

namespace TranscribeDotNet.Native;

internal static class NativeLibraryLoader
{
    private static int _registered;

    public static void Register()
    {
        if (Interlocked.CompareExchange(ref _registered, 1, 0) != 0)
            return;

        NativeLibrary.SetDllImportResolver(typeof(NativeMethods).Assembly, Resolve);
    }

    private static IntPtr Resolve(string libraryName, Assembly assembly, DllImportSearchPath? searchPath)
    {
        if (!string.Equals(libraryName, "transcribe", StringComparison.Ordinal))
            return IntPtr.Zero;

        var explicitLib = Environment.GetEnvironmentVariable("TRANSCRIBE_LIBRARY");
        if (!string.IsNullOrWhiteSpace(explicitLib))
        {
            var full = Path.GetFullPath(explicitLib);
            if (NativeLibrary.TryLoad(full, out var h))
                return h;
            throw new DllNotFoundException($"TRANSCRIBE_LIBRARY was set but could not be loaded: '{full}'.");
        }

        var artifactDir = Environment.GetEnvironmentVariable("TRANSCRIBE_ARTIFACT_DIR");
        if (!string.IsNullOrWhiteSpace(artifactDir))
        {
            var handle = TryLoadFromArtifactDir(Path.GetFullPath(artifactDir));
            if (handle != IntPtr.Zero)
                return handle;
            throw new DllNotFoundException($"TRANSCRIBE_ARTIFACT_DIR was set but libtranscribe was not found/loadable in '{Path.GetFullPath(artifactDir)}'.");
        }

        if (NativeLibrary.TryLoad(libraryName, assembly, searchPath, out var defaultHandle))
            return defaultHandle;

        // Fallback: look for a native bundle directory next to the app/base dir.
        var baseDir = AppContext.BaseDirectory;
        var candidate = Path.Combine(baseDir, LibraryFileName());
        if (NativeLibrary.TryLoad(candidate, out var localHandle))
            return localHandle;

        return IntPtr.Zero;
    }

    private static IntPtr TryLoadFromArtifactDir(string dir)
    {
        if (!Directory.Exists(dir))
            return IntPtr.Zero;

        // Preload ggml backends/libs when present so libtranscribe can resolve siblings.
        foreach (var dep in Directory.EnumerateFiles(dir, "libggml*.so*").OrderBy(p => p, StringComparer.Ordinal))
            NativeLibrary.TryLoad(dep, out _);

        var lib = Path.Combine(dir, LibraryFileName());
        if (NativeLibrary.TryLoad(lib, out var handle))
            return handle;

        return IntPtr.Zero;
    }

    private static string LibraryFileName()
    {
        if (OperatingSystem.IsWindows()) return "transcribe.dll";
        if (OperatingSystem.IsMacOS()) return "libtranscribe.dylib";
        return "libtranscribe.so";
    }
}
