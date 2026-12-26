using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using TranscribeDotNet.Native;

namespace TranscribeDotNet;

public sealed record TurnInfo(int SampleRate, int MaxAudioMs, int FrameSamples, bool HasSpeech, double Threshold);

public sealed class TurnOptions
{
    /// <summary>Probability threshold for "ended". Negative uses the model default.</summary>
    public double Threshold { get; set; } = -1;
}

public sealed record TurnResult(
    float Probability,
    bool Ended,
    int ProbabilityCount,
    long FirstFrame,
    IReadOnlyList<float> Probabilities,
    int SpeechProbabilityCount,
    long SpeechFirstFrame,
    IReadOnlyList<float> SpeechProbabilities);

/// <summary>End-of-turn detection session for a TURN model.</summary>
public sealed unsafe class TurnSession : IDisposable
{
    private readonly Model _model;
    private transcribe_turn_session* _session;
    private int _disposed;
    private GCHandle _abortHandle;

    internal TurnSession(Model model, transcribe_turn_session* session)
    {
        _model = model;
        _session = session;
    }

    public static TurnSession Create(Model model, int threads = 0)
    {
        ArgumentNullException.ThrowIfNull(model);
        model.ThrowIfDisposed();

        transcribe_turn_session_params p;
        NativeMethods.transcribe_turn_session_params_init(&p);
        p.n_threads = threads;

        transcribe_turn_session* session = null;
        var st = Interop.ToStatus(NativeMethods.transcribe_turn_session_init(model.Handle, &p, &session));
        Interop.Check(st, "create turn session");
        if (session is null)
            throw new TranscribeException(TranscribeStatus.Backend, "create turn session failed: native returned null.");
        return new TurnSession(model, session);
    }

    public TurnInfo GetInfo()
    {
        ThrowIfDisposed();
        transcribe_turn_info info;
        NativeMethods.transcribe_turn_info_init(&info);
        var st = Interop.ToStatus(NativeMethods.transcribe_turn_get_info(_model.Handle, &info));
        Interop.Check(st, "turn info");
        return new TurnInfo(info.sample_rate, info.max_audio_ms, info.frame_samples, info.has_speech != 0, info.threshold);
    }

    public TurnResult Run(ReadOnlySpan<float> pcm, TurnOptions? options = null, CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        options ??= new TurnOptions();
        _model.EnterCompute("A stream is active on this model; finish or reset it before turn run().");
        InstallAbort(cancellationToken);
        try
        {
            ThrowIfDisposed();
            fixed (float* pPcm = pcm)
            {
                var p = BuildParams(options);
                var st = Interop.ToStatus(NativeMethods.transcribe_turn_run(_session, pPcm, pcm.Length, &p));
                Interop.Check(st, "turn run");
                return ReadResult();
            }
        }
        finally
        {
            ClearAbort();
            _model.ExitCompute();
        }
    }

    public TurnResult Feed(ReadOnlySpan<float> pcm, CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        _model.EnterCompute("A stream is active on this model; finish or reset it before turn feed().");
        InstallAbort(cancellationToken);
        try
        {
            ThrowIfDisposed();
            fixed (float* pPcm = pcm)
            {
                var st = Interop.ToStatus(NativeMethods.transcribe_turn_stream_feed(_session, pPcm, pcm.Length));
                Interop.Check(st, "turn stream feed");
                return ReadResult();
            }
        }
        finally
        {
            ClearAbort();
            _model.ExitCompute();
        }
    }

    public TurnResult Flush(CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        _model.EnterCompute("A stream is active on this model; finish or reset it before turn flush().");
        InstallAbort(cancellationToken);
        try
        {
            ThrowIfDisposed();
            var st = Interop.ToStatus(NativeMethods.transcribe_turn_stream_flush(_session));
            Interop.Check(st, "turn stream flush");
            return ReadResult();
        }
        finally
        {
            ClearAbort();
            _model.ExitCompute();
        }
    }

    public void ResetStream() { ThrowIfDisposed(); NativeMethods.transcribe_turn_stream_reset(_session); }

    public TranscribeTimings GetTimings()
    {
        ThrowIfDisposed();
        transcribe_timings t;
        NativeMethods.transcribe_timings_init(&t);
        var st = Interop.ToStatus(NativeMethods.transcribe_turn_get_timings(_session, &t));
        Interop.Check(st, "turn timings");
        return new TranscribeTimings(t.load_ms, t.mel_ms, t.encode_ms, t.decode_ms);
    }

    private TurnResult ReadResult()
    {
        transcribe_turn_result r;
        NativeMethods.transcribe_turn_result_init(&r);
        var st = Interop.ToStatus(NativeMethods.transcribe_turn_get_result(_session, &r));
        Interop.Check(st, "turn get result");

        float[] probs = [];
        if (r.n_probs > 0)
        {
            var p = NativeMethods.transcribe_turn_probs(_session);
            if (p is not null)
            {
                probs = new float[r.n_probs];
                new ReadOnlySpan<float>(p, r.n_probs).CopyTo(probs);
            }
        }

        float[] speech = [];
        if (r.n_speech_probs > 0)
        {
            var p = NativeMethods.transcribe_turn_speech_probs(_session);
            if (p is not null)
            {
                speech = new float[r.n_speech_probs];
                new ReadOnlySpan<float>(p, r.n_speech_probs).CopyTo(speech);
            }
        }

        return new TurnResult(r.p, r.ended != 0, r.n_probs, r.first_frame, probs, r.n_speech_probs, r.speech_first_frame, speech);
    }

    private static transcribe_turn_params BuildParams(TurnOptions options)
    {
        transcribe_turn_params p;
        NativeMethods.transcribe_turn_params_init(&p);
        p.threshold = options.Threshold;
        return p;
    }

    private void InstallAbort(CancellationToken token)
    {
        ClearAbort();
        if (!token.CanBeCanceled) return;
        var state = new AbortState(token);
        _abortHandle = GCHandle.Alloc(state);
        NativeMethods.transcribe_turn_set_abort_callback(_session, &AbortCallback, (void*)GCHandle.ToIntPtr(_abortHandle));
    }

    private void ClearAbort()
    {
        if (_session is not null)
            NativeMethods.transcribe_turn_set_abort_callback(_session, null, null);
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
                NativeMethods.transcribe_turn_session_free(_session);
                _session = null;
            }
        }
        GC.SuppressFinalize(this);
    }
}
