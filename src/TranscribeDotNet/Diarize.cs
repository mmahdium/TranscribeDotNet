using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using TranscribeDotNet.Native;

namespace TranscribeDotNet;

public sealed record DiarizeInfo(int SampleRate, int MaxSpeakers, bool SupportsStreaming);
public sealed record DiarizeResult(long ProcessedMs, IReadOnlyList<SpeakerSegment> Segments);

/// <summary>Speaker diarization session for a DIARIZE model ("who spoke when").</summary>
public sealed unsafe class DiarizeSession : IDisposable
{
    private readonly Model _model;
    private transcribe_diarize_session* _session;
    private int _disposed;
    private GCHandle _abortHandle;

    internal DiarizeSession(Model model, transcribe_diarize_session* session)
    {
        _model = model;
        _session = session;
    }

    public static DiarizeSession Create(Model model, int threads = 0)
    {
        ArgumentNullException.ThrowIfNull(model);
        model.ThrowIfDisposed();

        transcribe_diarize_session_params p;
        NativeMethods.transcribe_diarize_session_params_init(&p);
        p.n_threads = threads;

        transcribe_diarize_session* session = null;
        var st = Interop.ToStatus(NativeMethods.transcribe_diarize_session_init(model.Handle, &p, &session));
        Interop.Check(st, "create diarize session");
        if (session is null)
            throw new TranscribeException(TranscribeStatus.Backend, "create diarize session failed: native returned null.");
        return new DiarizeSession(model, session);
    }

    public DiarizeInfo GetInfo()
    {
        ThrowIfDisposed();
        transcribe_diarize_info info;
        NativeMethods.transcribe_diarize_info_init(&info);
        var st = Interop.ToStatus(NativeMethods.transcribe_diarize_get_info(_model.Handle, &info));
        Interop.Check(st, "diarize info");
        return new DiarizeInfo(info.sample_rate, info.max_speakers, info.supports_streaming != 0);
    }

    public DiarizeResult Run(ReadOnlySpan<float> pcm, CancellationToken cancellationToken = default)
        => Run(pcm, new DiarizeRunOptions { CancellationToken = cancellationToken });

    public DiarizeResult Run(ReadOnlySpan<float> pcm, DiarizeRunOptions options)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(options);
        _model.EnterCompute("A stream is active on this model; finish or reset it before diarize run().");
        InstallAbort(options.CancellationToken);
        try
        {
            ThrowIfDisposed();
            fixed (float* pPcm = pcm)
            {
                transcribe_diarize_params p;
                NativeMethods.transcribe_diarize_params_init(&p);
                transcribe_sortformer_diarize_ext sortformer = default;
                transcribe_nemotron3_diar_diarize_ext nemotron = default;
                ApplyDiarizeExtension(options.Extension, ref p, &sortformer, &nemotron);
                var st = Interop.ToStatus(NativeMethods.transcribe_diarize_run(_session, pPcm, pcm.Length, &p));
                Interop.Check(st, "diarize run");
                return ReadResult();
            }
        }
        finally
        {
            ClearAbort();
            _model.ExitCompute();
        }
    }

    /// <summary>Runs diarization on a background thread. Cancellation is bridged via the native abort callback.</summary>
    public Task<DiarizeResult> RunAsync(float[] pcm, DiarizeRunOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(pcm);
        options ??= new DiarizeRunOptions();
        return Task.Run(() => Run(pcm, options), options.CancellationToken);
    }

    public void BeginStream() => BeginStream(null);

    public void BeginStream(DiarizeRunOptions? options)
    {
        ThrowIfDisposed();
        options ??= new DiarizeRunOptions();
        _model.EnterCompute("A stream is active on this model; finish or reset it before diarize stream begin().");
        try
        {
            ThrowIfDisposed();
            transcribe_diarize_params p;
            NativeMethods.transcribe_diarize_params_init(&p);
            transcribe_sortformer_diarize_ext sortformer = default;
            transcribe_nemotron3_diar_diarize_ext nemotron = default;
            ApplyDiarizeExtension(options.Extension, ref p, &sortformer, &nemotron);
            var st = Interop.ToStatus(NativeMethods.transcribe_diarize_stream_begin(_session, &p));
            Interop.Check(st, "diarize stream begin");
        }
        finally { _model.ExitCompute(); }
    }

    private static void ApplyDiarizeExtension(DiarizeExtension? ext, ref transcribe_diarize_params p,
        transcribe_sortformer_diarize_ext* sortformer, transcribe_nemotron3_diar_diarize_ext* nemotron)
    {
        if (ext is null) return;
        switch (ext)
        {
            case SortformerDiarizeExtension x:
                NativeMethods.transcribe_sortformer_diarize_ext_init(sortformer);
                sortformer->preset = (transcribe_sortformer_preset)x.Preset;
                p.family = &sortformer->ext;
                return;
            case Nemotron3DiarizeExtension x:
                NativeMethods.transcribe_nemotron3_diar_diarize_ext_init(nemotron);
                nemotron->preset = (transcribe_nemotron3_diar_preset)x.Preset;
                p.family = &nemotron->ext;
                return;
            default:
                throw new NotSupportedException($"Diarize extension type '{ext.GetType().Name}' is not supported.");
        }
    }

    public DiarizeResult Feed(ReadOnlySpan<float> pcm, CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        _model.EnterCompute("A stream is active on this model; finish or reset it before diarize feed().");
        InstallAbort(cancellationToken);
        try
        {
            ThrowIfDisposed();
            fixed (float* pPcm = pcm)
            {
                var st = Interop.ToStatus(NativeMethods.transcribe_diarize_stream_feed(_session, pPcm, pcm.Length));
                Interop.Check(st, "diarize stream feed");
                return ReadResult();
            }
        }
        finally
        {
            ClearAbort();
            _model.ExitCompute();
        }
    }

    public DiarizeResult Flush(CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        _model.EnterCompute("A stream is active on this model; finish or reset it before diarize flush().");
        InstallAbort(cancellationToken);
        try
        {
            ThrowIfDisposed();
            var st = Interop.ToStatus(NativeMethods.transcribe_diarize_stream_flush(_session));
            Interop.Check(st, "diarize stream flush");
            return ReadResult();
        }
        finally
        {
            ClearAbort();
            _model.ExitCompute();
        }
    }

    public void ResetStream() { ThrowIfDisposed(); NativeMethods.transcribe_diarize_stream_reset(_session); }

    public TranscribeTimings GetTimings()
    {
        ThrowIfDisposed();
        transcribe_timings t;
        NativeMethods.transcribe_timings_init(&t);
        var st = Interop.ToStatus(NativeMethods.transcribe_diarize_get_timings(_session, &t));
        Interop.Check(st, "diarize timings");
        return new TranscribeTimings(t.load_ms, t.mel_ms, t.encode_ms, t.decode_ms);
    }

    private DiarizeResult ReadResult()
    {
        transcribe_diarize_result r;
        NativeMethods.transcribe_diarize_result_init(&r);
        var st = Interop.ToStatus(NativeMethods.transcribe_diarize_get_result(_session, &r));
        Interop.Check(st, "diarize get result");

        var n = NativeMethods.transcribe_diarize_n_segments(_session);
        var segments = new List<SpeakerSegment>(Math.Max(0, n));
        for (var i = 0; i < n; i++)
        {
            transcribe_speaker_segment row;
            NativeMethods.transcribe_speaker_segment_init(&row);
            var gst = Interop.ToStatus(NativeMethods.transcribe_diarize_get_segment(_session, i, &row));
            if (gst != TranscribeStatus.Ok) continue;
            segments.Add(new SpeakerSegment(row.t0_ms, row.t1_ms, row.speaker_id, row.p));
        }

        return new DiarizeResult(r.processed_ms, segments);
    }

    private void InstallAbort(CancellationToken token)
    {
        ClearAbort();
        if (!token.CanBeCanceled) return;
        var state = new AbortState(token);
        _abortHandle = GCHandle.Alloc(state);
        NativeMethods.transcribe_diarize_set_abort_callback(_session, &AbortCallback, (void*)GCHandle.ToIntPtr(_abortHandle));
    }

    private void ClearAbort()
    {
        if (_session is not null)
            NativeMethods.transcribe_diarize_set_abort_callback(_session, null, null);
        if (_abortHandle.IsAllocated)
            _abortHandle.Free();
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static byte AbortCallback(void* userData)
    {
        if (userData is null) return 0;
        try
        {
            var handle = GCHandle.FromIntPtr((IntPtr)userData);
            if (handle.Target is AbortState state)
                return state.Token.IsCancellationRequested ? (byte)1 : (byte)0;
        }
        catch { }
        return 0;
    }

    private sealed class AbortState(CancellationToken token) { public CancellationToken Token = token; }
    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(_disposed != 0, this);

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        lock (_model.Gate) // waits for an in-flight run
        {
            ClearAbort();
            if (_session is not null)
            {
                NativeMethods.transcribe_diarize_session_free(_session);
                _session = null;
            }
        }
        GC.SuppressFinalize(this);
    }
}
