using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using TranscribeDotNet.Native;

namespace TranscribeDotNet;

internal static unsafe class Interop
{
    public static string PtrToStringUTF8(sbyte* ptr)
    {
        if (ptr is null) return string.Empty;
        return Marshal.PtrToStringUTF8((IntPtr)ptr) ?? string.Empty;
    }

    public static string? PtrToNullableStringUTF8(sbyte* ptr)
    {
        if (ptr is null) return null;
        var s = Marshal.PtrToStringUTF8((IntPtr)ptr);
        return string.IsNullOrEmpty(s) ? null : s;
    }

    public static IntPtr StringToUtf8(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return Marshal.StringToCoTaskMemUTF8(value);
    }

    public static void FreeUtf8(IntPtr ptr)
    {
        if (ptr != IntPtr.Zero)
            Marshal.FreeCoTaskMem(ptr);
    }

    public static void Check(TranscribeStatus status, string context, Transcript? partial = null)
    {
        if (status == TranscribeStatus.Ok) return;
        var native = PtrToStringUTF8(NativeMethods.transcribe_status_string((int)status));
        var message = string.IsNullOrEmpty(native) ? $"{context} failed ({status})." : $"{context} failed: {native} ({status}).";

        switch (status)
        {
            case TranscribeStatus.Aborted:
                throw new TranscribeAbortedException(message, partial);
            case TranscribeStatus.OutputTruncated:
            case TranscribeStatus.OutputRepetition:
                throw new TranscribeOutputException(status, message, partial);
            default:
                throw new TranscribeException(status, message);
        }
    }

    public static TranscribeStatus ToStatus(transcribe_status status) => (TranscribeStatus)status;

    // userData is the boxed CancellationToken rooted by a session's InstallAbort. Native polls it on the run thread.
    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    internal static byte AbortCallback(void* userData)
    {
        if (userData is null) return 0;
        try
        {
            return GCHandle.FromIntPtr((IntPtr)userData).Target is CancellationToken { IsCancellationRequested: true } ? (byte)1 : (byte)0;
        }
        catch
        {
            return 0; // Never throw across native boundary.
        }
    }
}
