using System.Runtime.InteropServices;
using TranscribeDotNet.Native;

namespace TranscribeDotNet;

/// <summary>Global/runtime entry points for the native transcribe.cpp library.</summary>
public static unsafe class TranscribeRuntime
{
    /// <summary>Native library version string (MAJOR.MINOR.PATCH).</summary>
    public static string Version => Interop.PtrToStringUTF8(NativeMethods.transcribe_version());

    /// <summary>Short git commit the native library was built from, or "unknown".</summary>
    public static string VersionCommit => Interop.PtrToStringUTF8(NativeMethods.transcribe_version_commit());

    /// <summary>Human-readable description of a native status code.</summary>
    public static string StatusString(TranscribeStatus status) =>
        Interop.PtrToStringUTF8(NativeMethods.transcribe_status_string((int)status));

    /// <summary>Registers/loads available compute backends using the package-local default.</summary>
    public static void InitBackends()
    {
        var st = Interop.ToStatus(NativeMethods.transcribe_init_backends_default());
        Interop.Check(st, "init backends");
    }

    /// <summary>Registers/loads compute backends from an explicit artifact directory.</summary>
    public static void InitBackends(string artifactDir)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(artifactDir);
        var ptr = Interop.StringToUtf8(artifactDir);
        try
        {
            var st = Interop.ToStatus(NativeMethods.transcribe_init_backends((sbyte*)ptr));
            Interop.Check(st, $"init backends from '{artifactDir}'");
        }
        finally
        {
            Interop.FreeUtf8(ptr);
        }
    }

    /// <summary>Whether a backend request can be satisfied by a registered device.</summary>
    public static bool BackendAvailable(TranscribeBackend backend) =>
        NativeMethods.transcribe_backend_available((transcribe_backend_request)backend) != 0;

    /// <summary>Lists registered compute devices.</summary>
    public static IReadOnlyList<TranscribeDeviceInfo> GetDevices()
    {
        var count = NativeMethods.transcribe_device_count();
        var devices = new List<TranscribeDeviceInfo>(Math.Max(0, count));
        for (var i = 0; i < count; i++)
        {
            var handle = NativeMethods.transcribe_device_get(i);
            if (handle is null) continue;
            var info = new transcribe_device_info();
            NativeMethods.transcribe_device_info_init(&info);
            var st = Interop.ToStatus(NativeMethods.transcribe_device_get_info(handle, &info));
            if (st != TranscribeStatus.Ok) continue;
            devices.Add(new TranscribeDeviceInfo(
                Index: i,
                Name: Interop.PtrToStringUTF8(info.name),
                Description: Interop.PtrToStringUTF8(info.description),
                Kind: Interop.PtrToStringUTF8(info.kind),
                DeviceId: Interop.PtrToNullableStringUTF8(info.device_id),
                DeviceUuid: Interop.PtrToNullableStringUTF8(info.device_uuid),
                MemoryTotalBytes: info.memory_total,
                MemoryFreeBytes: info.memory_free,
                DeviceType: (TranscribeDeviceType)info.device_type));
        }
        return devices;
    }
}

/// <summary>Native compute device type.</summary>
public enum TranscribeDeviceType
{
    Cpu = 0,
    Gpu = 1,
    IntegratedGpu = 2,
    Accelerator = 3,
}

/// <summary>Information about a registered compute device.</summary>
public sealed record TranscribeDeviceInfo(
    int Index,
    string Name,
    string Description,
    string Kind,
    string? DeviceId,
    string? DeviceUuid,
    ulong MemoryTotalBytes,
    ulong MemoryFreeBytes,
    TranscribeDeviceType DeviceType);
