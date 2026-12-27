using TranscribeDotNet.Native;

namespace TranscribeDotNet;

/// <summary>Active streaming transcription on a <see cref="Session"/>.</summary>
public sealed unsafe class TranscribeStream : IDisposable
{
    private readonly Model _model;
    private readonly Session _session;
    private int _disposed;
    private int _leaseReleased;

    internal TranscribeStream(Model model, Session session)
    {
        _model = model;
        _session = session;
    }

    public TranscribeStreamState State
    {
        get
        {
            ThrowIfDisposed();
            return (TranscribeStreamState)NativeMethods.transcribe_stream_get_state(_session.Handle);
        }
    }

    public int Revision
    {
        get
        {
            ThrowIfDisposed();
            return NativeMethods.transcribe_stream_revision(_session.Handle);
        }
    }

    public int CommittedSegments
    {
        get
        {
            ThrowIfDisposed();
            return NativeMethods.transcribe_stream_n_committed_segments(_session.Handle);
        }
    }

    public int CommittedWords
    {
        get
        {
            ThrowIfDisposed();
            return NativeMethods.transcribe_stream_n_committed_words(_session.Handle);
        }
    }

    public int CommittedTokens
    {
        get
        {
            ThrowIfDisposed();
            return NativeMethods.transcribe_stream_n_committed_tokens(_session.Handle);
        }
    }

    public TranscribeStatus LastStatus
    {
        get
        {
            ThrowIfDisposed();
            return Interop.ToStatus(NativeMethods.transcribe_stream_last_status(_session.Handle));
        }
    }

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
                var st = Interop.ToStatus(
                    NativeMethods.transcribe_stream_feed(_session.Handle, p, pcm.Length, &update));
                if (st != TranscribeStatus.Ok)
                    Interop.Check(st, "stream feed");
                return ToUpdate(update);
            }
        }
        catch
        {
            // Rejected input (empty or non-finite PCM) leaves the stream ACTIVE and keeps the lease; a terminal failure ends it.
            if (State == TranscribeStreamState.Failed) ReleaseLeaseOnce();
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
            var st = Interop.ToStatus(NativeMethods.transcribe_stream_finalize(_session.Handle, &update));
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
        var st = Interop.ToStatus(NativeMethods.transcribe_stream_get_text(_session.Handle, &text));
        Interop.Check(st, "stream get text");
        return new StreamText(
            Interop.PtrToStringUtf8(text.full_text),
            text.full_text_bytes,
            Interop.PtrToStringUtf8(text.committed_text),
            text.committed_text_bytes,
            Interop.PtrToStringUtf8(text.tentative_text),
            text.tentative_text_bytes,
            text.raw_tentative_start_bytes);
    }

    /// <summary>Current raw transcript snapshot (same as session result accessors).</summary>
    public Transcript GetTranscript()
    {
        ThrowIfDisposed();
        return _session.ReadTranscript();
    }

    public void Reset()
    {
        if (_disposed != 0) return;
        _model.EnterStreamCompute();
        try
        {
            // A stream that already ended no longer owns the session's stream state.
            if (_leaseReleased == 0)
            {
                NativeMethods.transcribe_stream_reset(_session.Handle);
                ReleaseLeaseOnce();
            }
        }
        finally
        {
            _model.ExitCompute();
        }
    }

    private static StreamUpdate ToUpdate(transcribe_stream_update u) =>
        new(u.result_changed != 0, u.is_final != 0, u.revision, u.input_received_ms, u.audio_committed_ms,
            u.buffered_ms, u.committed_changed != 0, u.tentative_changed != 0);

    // Session.Dispose frees the native session, so every call goes through its throwing handle.
    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed != 0, this);
        _ = _session.Handle;
    }

    private void ReleaseLeaseOnce()
    {
        if (Interlocked.Exchange(ref _leaseReleased, 1) != 0) return;
        _session.EndStream();
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        lock (_model.Gate) // waits for an in-flight feed; dispose must not throw
        {
            try
            {
                if (!_session.IsDisposed && _leaseReleased == 0)
                    NativeMethods.transcribe_stream_reset(_session.Handle);
            }
            catch
            {
                /* dispose must not throw */
            }

            ReleaseLeaseOnce();
        }
    }
}