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
            NativeContract.ValidateLibraryPath(full);
            PreloadSiblings(Path.GetDirectoryName(full));
            if (NativeLibrary.TryLoad(full, out var h))
            {
                ValidateLoadedVersion(h, full);
                return h;
            }

            throw new DllNotFoundException($"TRANSCRIBE_LIBRARY was set but could not be loaded: '{full}'.");
        }

        var artifactDir = Environment.GetEnvironmentVariable("TRANSCRIBE_ARTIFACT_DIR");
        if (!string.IsNullOrWhiteSpace(artifactDir))
        {
            var dir = Path.GetFullPath(artifactDir);
            NativeContract.ValidateArtifactDir(dir);
            PreloadSiblings(dir);
            var handle = TryLoadFromDir(dir);
            if (handle != IntPtr.Zero)
            {
                ValidateLoadedVersion(handle, dir);
                return handle;
            }

            throw new DllNotFoundException(
                $"TRANSCRIBE_ARTIFACT_DIR was set but libtranscribe was not found/loadable in '{dir}'.");
        }

        if (NativeLibrary.TryLoad(libraryName, assembly, searchPath, out var defaultHandle))
        {
            // NuGet runtime packages place ggml libs next to libtranscribe under runtimes/<rid>/native/.
            PreloadSiblings(AppContext.BaseDirectory);
            ValidateLoadedVersion(defaultHandle, libraryName);
            return defaultHandle;
        }

        // Fallback: look for a native bundle directory next to the app/base dir.
        var baseDir = AppContext.BaseDirectory;
        PreloadSiblings(baseDir);
        var candidate = Path.Combine(baseDir, LibraryFileName());
        if (File.Exists(candidate))
            NativeContract.ValidateLibraryPath(candidate);
        if (NativeLibrary.TryLoad(candidate, out var localHandle))
        {
            ValidateLoadedVersion(localHandle, candidate);
            return localHandle;
        }

        return IntPtr.Zero;
    }

    private static IntPtr TryLoadFromDir(string dir)
    {
        var lib = Path.Combine(dir, LibraryFileName());
        if (NativeLibrary.TryLoad(lib, out var handle))
            return handle;
        return IntPtr.Zero;
    }

    private static void PreloadSiblings(string? dir)
    {
        if (string.IsNullOrEmpty(dir)) return;
        PreloadGgmlFromDir(dir);
        var runtimes = Path.Combine(dir, "runtimes");
        if (Directory.Exists(runtimes))
        {
            foreach (var so in Directory.EnumerateFiles(runtimes, "libggml*.so*", SearchOption.AllDirectories)
                         .OrderBy(p => p, StringComparer.Ordinal))
                NativeLibrary.TryLoad(so, out _);
        }
    }

    private static void PreloadGgmlFromDir(string dir)
    {
        if (!Directory.Exists(dir)) return;
        foreach (var dep in Directory.EnumerateFiles(dir, "libggml*.so*").OrderBy(p => p, StringComparer.Ordinal))
            NativeLibrary.TryLoad(dep, out _);
    }

    private static unsafe void ValidateLoadedVersion(IntPtr handle, string source)
    {
        if (!NativeLibrary.TryGetExport(handle, "transcribe_version", out var export))
            return;

        var fn = (delegate* unmanaged[Cdecl]<sbyte*>)export;
        var version = Interop.PtrToStringUtf8(fn());
        var actual = NativeContract.NormalizeVersion(version);
        var expected = NativeContract.NormalizeVersion(NativeContract.ExpectedVersion);
        if (!string.Equals(actual, expected, StringComparison.Ordinal))
            throw new DllNotFoundException(
                $"Native transcribe library version mismatch ({source}): expected {NativeContract.ExpectedVersion}, found '{version}'.");
    }

    private static string LibraryFileName()
    {
        if (OperatingSystem.IsWindows()) return "transcribe.dll";
        if (OperatingSystem.IsMacOS()) return "libtranscribe.dylib";
        return "libtranscribe.so";
    }
}