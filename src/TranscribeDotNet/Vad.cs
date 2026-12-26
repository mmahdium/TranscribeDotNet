using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using TranscribeDotNet.Native;

namespace TranscribeDotNet;

public sealed record VadInfo(int SampleRate, int FrameSamples);

public sealed class VadOptions
{
    public double Threshold { get; set; } = 0.5;
    public double NegThreshold { get; set; } = -1; // default: max(threshold - 0.15, 0.01)
    public int MinSpeechMs { get; set; } = 250;
    public int MinSilenceMs { get; set; } = 100;
    public int SpeechPadMs { get; set; } = 30;
    public int MaxSpeechMs { get; set; } = 0;
}

public sealed record VadSegment(long StartSample, long EndSample);
public sealed record VadResult(int ProbabilityCount, long FirstFrame, IReadOnlyList<float> Probabilities, IReadOnlyList<VadSegment> Segments);

/// <summary>Voice activity detection session for a VAD model.</summary>
public sealed unsafe class VadSession : IDisposable
{
    private readonly Model _model;
    private transcribe_vad_session* _session;
    private int _disposed;
    private GCHandle _abortHandle;

    internal VadSession(Model model, transcribe_vad_session* session)
    {
        _model = model;
        _session = session;
    }

    public static VadSession Create(Model model, int threads = 0)
    {
        ArgumentNullException.ThrowIfNull(model);
        model.ThrowIfDisposed();

        transcribe_vad_session_params p;
        NativeMethods.transcribe_vad_session_params_init(&p);
        p.n_threads = threads;

        transcribe_vad_session* session = null;
        var st = Interop.ToStatus(NativeMethods.transcribe_vad_session_init(model.Handle, &p, &session));
        Interop.Check(st, "create vad session");
        if (session is null)
            throw new TranscribeException(TranscribeStatus.Backend, "create vad session failed: native returned null.");
        return new VadSession(model, session);
    }

    public VadInfo GetInfo()
    {
        ThrowIfDisposed();
        transcribe_vad_info info;
        NativeMethods.transcribe_vad_info_init(&info);
        var st = Interop.ToStatus(NativeMethods.transcribe_vad_get_info(_model.Handle, &info));
        Interop.Check(st, "vad info");
        return new VadInfo(info.sample_rate, info.frame_samples);
    }

    public VadResult Run(ReadOnlySpan<float> pcm, VadOptions? options = null, CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        options ??= new VadOptions();
        _model.EnterCompute("A stream is active on this model; finish or reset it before vad run().");
        InstallAbort(cancellationToken);
        try
        {
            ThrowIfDisposed();
            fixed (float* pPcm = pcm)
            {
                var p = BuildParams(options);
                var st = Interop.ToStatus(NativeMethods.transcribe_vad_run(_session, pPcm, pcm.Length, &p));
                Interop.Check(st, "vad run");
                return ReadResult(includeSegments: true);
            }
        }
        finally
        {
            ClearAbort();
            _model.ExitCompute();
        }
    }

    public VadResult Feed(ReadOnlySpan<float> pcm, CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        _model.EnterCompute("A stream is active on this model; finish or reset it before vad feed().");
        InstallAbort(cancellationToken);
        try
        {
            ThrowIfDisposed();
            fixed (float* pPcm = pcm)
            {
                var st = Interop.ToStatus(NativeMethods.transcribe_vad_stream_feed(_session, pPcm, pcm.Length));
                Interop.Check(st, "vad stream feed");
                return ReadResult(includeSegments: false);
            }
        }
        finally
        {
            ClearAbort();
            _model.ExitCompute();
        }
    }

    public VadResult Flush(CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        _model.EnterCompute("A stream is active on this model; finish or reset it before vad flush().");
        InstallAbort(cancellationToken);
        try
        {
            ThrowIfDisposed();
            var st = Interop.ToStatus(NativeMethods.transcribe_vad_stream_flush(_session));
            Interop.Check(st, "vad stream flush");
            return ReadResult(includeSegments: false);
        }
        finally
        {
            ClearAbort();
            _model.ExitCompute();
        }
    }

    public void ResetStream() { ThrowIfDisposed(); NativeMethods.transcribe_vad_stream_reset(_session); }

    public TranscribeTimings GetTimings()
    {
        ThrowIfDisposed();
        transcribe_timings t;
        NativeMethods.transcribe_timings_init(&t);
        var st = Interop.ToStatus(NativeMethods.transcribe_vad_get_timings(_session, &t));
        Interop.Check(st, "vad timings");
        return new TranscribeTimings(t.load_ms, t.mel_ms, t.encode_ms, t.decode_ms);
    }

    private VadResult ReadResult(bool includeSegments)
    {
        transcribe_vad_result r;
        NativeMethods.transcribe_vad_result_init(&r);
        var st = Interop.ToStatus(NativeMethods.transcribe_vad_get_result(_session, &r));
        Interop.Check(st, "vad get result");

        float[] probs = [];
        if (r.n_probs > 0)
        {
            var p = NativeMethods.transcribe_vad_probs(_session);
            if (p is not null)
            {
                probs = new float[r.n_probs];
                new ReadOnlySpan<float>(p, r.n_probs).CopyTo(probs);
            }
        }

        IReadOnlyList<VadSegment> segments = [];
        if (includeSegments && r.n_segments > 0)
        {
            var list = new List<VadSegment>(r.n_segments);
            for (var i = 0; i < r.n_segments; i++)
            {
                transcribe_vad_segment seg;
                NativeMethods.transcribe_vad_segment_init(&seg);
                var sst = Interop.ToStatus(NativeMethods.transcribe_vad_get_segment(_session, i, &seg));
                if (sst != TranscribeStatus.Ok) continue;
                list.Add(new VadSegment(seg.start_sample, seg.end_sample));
            }
            segments = list;
        }

        return new VadResult(r.n_probs, r.first_frame, probs, segments);
    }

    private static transcribe_vad_params BuildParams(VadOptions options)
    {
        transcribe_vad_params p;
        NativeMethods.transcribe_vad_params_init(&p);
        p.threshold = options.Threshold;
        p.neg_threshold = options.NegThreshold;
        p.min_speech_ms = options.MinSpeechMs;
        p.min_silence_ms = options.MinSilenceMs;
        p.speech_pad_ms = options.SpeechPadMs;
        p.max_speech_ms = options.MaxSpeechMs;
        return p;
    }

    private void InstallAbort(CancellationToken token)
    {
        ClearAbort();
        if (!token.CanBeCanceled) return;
        var state = new AbortState(token);
        _abortHandle = GCHandle.Alloc(state);
        NativeMethods.transcribe_vad_set_abort_callback(_session, &AbortCallback, (void*)GCHandle.ToIntPtr(_abortHandle));
    }

    private void ClearAbort()
    {
        if (_session is not null)
            NativeMethods.transcribe_vad_set_abort_callback(_session, null, null);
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
                NativeMethods.transcribe_vad_session_free(_session);
                _session = null;
            }
        }
        GC.SuppressFinalize(this);
    }
}
