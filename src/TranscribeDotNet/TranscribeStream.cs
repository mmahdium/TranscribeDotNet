using TranscribeDotNet.Native;

namespace TranscribeDotNet;

/// <summary>Active streaming transcription on a <see cref="Session"/>.</summary>
public sealed unsafe class TranscribeStream : IDisposable
{
    private readonly Model _model;
    private readonly Session _session;
    private transcribe_session* _sessionHandle;
    private int _disposed;
    private int _leaseReleased;

    internal TranscribeStream(Model model, Session session, transcribe_session* sessionHandle)
    {
        _model = model;
        _session = session;
        _sessionHandle = sessionHandle;
    }

    public TranscribeStreamState State
    {
        get { ThrowIfDisposed(); return (TranscribeStreamState)NativeMethods.transcribe_stream_get_state(_sessionHandle); }
    }

    public int Revision { get { ThrowIfDisposed(); return NativeMethods.transcribe_stream_revision(_sessionHandle); } }
    public int CommittedSegments { get { ThrowIfDisposed(); return NativeMethods.transcribe_stream_n_committed_segments(_sessionHandle); } }
    public int CommittedWords { get { ThrowIfDisposed(); return NativeMethods.transcribe_stream_n_committed_words(_sessionHandle); } }
    public int CommittedTokens { get { ThrowIfDisposed(); return NativeMethods.transcribe_stream_n_committed_tokens(_sessionHandle); } }
    public TranscribeStatus LastStatus { get { ThrowIfDisposed(); return Interop.ToStatus(NativeMethods.transcribe_stream_last_status(_sessionHandle)); } }

    public StreamUpdate Feed(ReadOnlySpan<float> pcm)
    {
        ThrowIfDisposed();
        _model.EnterStreamCompute();
        try
        {
            fixed (float* p = pcm)
            {
                transcribe_stream_update update;
                NativeMethods.transcribe_stream_update_init(&update);
                var st = Interop.ToStatus(NativeMethods.transcribe_stream_feed(_sessionHandle, p, pcm.Length, &update));
                if (st != TranscribeStatus.Ok)
                {
                    ReleaseLeaseOnce();
                    Interop.Check(st, "stream feed");
                }
                return ToUpdate(update);
            }
        }
        catch
        {
            if (_sessionHandle is not null && State == TranscribeStreamState.Failed)
                ReleaseLeaseOnce();
            throw;
        }
        finally
        {
            _model.ExitCompute();
        }
    }

    public StreamUpdate FinalizeStream()
    {
        ThrowIfDisposed();
        _model.EnterStreamCompute();
        try
        {
            transcribe_stream_update update;
            NativeMethods.transcribe_stream_update_init(&update);
            var st = Interop.ToStatus(NativeMethods.transcribe_stream_finalize(_sessionHandle, &update));
            if (st != TranscribeStatus.Ok)
            {
                ReleaseLeaseOnce();
                Interop.Check(st, "stream finalize");
            }
            ReleaseLeaseOnce();
            return ToUpdate(update);
        }
        catch
        {
            // finalize may have transitioned to FAILED
            if (State == TranscribeStreamState.Failed) ReleaseLeaseOnce();
            throw;
        }
        finally
        {
            _model.ExitCompute();
        }
    }

    public StreamText GetText()
    {
        ThrowIfDisposed();
        transcribe_stream_text text;
        NativeMethods.transcribe_stream_text_init(&text);
        var st = Interop.ToStatus(NativeMethods.transcribe_stream_get_text(_sessionHandle, &text));
        Interop.Check(st, "stream get text");
        return new StreamText(
            Interop.PtrToStringUTF8(text.full_text),
            text.full_text_bytes,
            Interop.PtrToStringUTF8(text.committed_text),
            text.committed_text_bytes,
            Interop.PtrToStringUTF8(text.tentative_text),
            text.tentative_text_bytes,
            text.raw_tentative_start_bytes);
    }

    /// <summary>Current raw transcript snapshot (same as session result accessors).</summary>
    public Transcript GetTranscript() => _session.ReadTranscript();

    public void Reset()
    {
        if (_disposed != 0) return;
        NativeMethods.transcribe_stream_reset(_sessionHandle);
        ReleaseLeaseOnce();
    }

    private static StreamUpdate ToUpdate(transcribe_stream_update u) =>
        new(u.result_changed != 0, u.is_final != 0, u.revision, u.input_received_ms, u.audio_committed_ms, u.buffered_ms, u.committed_changed != 0, u.tentative_changed != 0);

    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(_disposed != 0, this);

    private void ReleaseLeaseOnce()
    {
        if (Interlocked.Exchange(ref _leaseReleased, 1) != 0) return;
        _session.EndStream();
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        try
        {
            if (_sessionHandle is not null)
                NativeMethods.transcribe_stream_reset(_sessionHandle);
        }
        catch { /* dispose must not throw */ }
        ReleaseLeaseOnce();
        _sessionHandle = null;
        GC.SuppressFinalize(this);
    }
}
