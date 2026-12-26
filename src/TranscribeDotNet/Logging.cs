using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using TranscribeDotNet.Native;

namespace TranscribeDotNet;

public enum TranscribeLogLevel
{
    None = 0,
    Info = 1,
    Warn = 2,
    Error = 3,
    Debug = 4,
    Continuation = 5,
}

/// <summary>Controls native transcribe.cpp/ggml logging.</summary>
public static unsafe class TranscribeLog
{
    private static readonly Lock _gate = new();
    private static Action<TranscribeLogLevel, string>? _callback;

    /// <summary>
    /// Routes native logs to <paramref name="callback"/>.
    /// Pass <c>null</c> to disable native logging (same as <see cref="Disable"/>).
    /// If never called, native logs go to stderr (library default).
    /// Call once at startup, before any model or session exists. The native 0.x contract does not support changing the log sink later.
    /// </summary>
    public static void SetCallback(Action<TranscribeLogLevel, string>? callback)
    {
        lock (_gate)
        {
            _callback = callback;
            if (callback is null)
            {
                NativeMethods.transcribe_log_set(null, null); // disable
                return;
            }

            NativeMethods.transcribe_log_set(&OnLog, null);
        }
    }

    /// <summary>Disables native logging.</summary>
    public static void Disable() => SetCallback(null);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void OnLog(transcribe_log_level level, sbyte* msg, void* userData)
    {
        Action<TranscribeLogLevel, string>? callback;
        lock (_gate)
            callback = _callback;

        if (callback is null) return;

        try
        {
            callback((TranscribeLogLevel)level, Interop.PtrToStringUTF8(msg));
        }
        catch
        {
            // Never throw across native boundary.
        }
    }
}
