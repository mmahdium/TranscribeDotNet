using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using TranscribeDotNet.Native;

namespace TranscribeDotNet;

public sealed record LangIdInfo(int SampleRate, int LabelCount, int MinAudioMs, int MaxAudioMs);

public sealed record LangIdCandidate(int Index, string Code, string Name, float Probability, float Logit);

public sealed record LangIdResult(int CandidateCount, float AllowedMass, IReadOnlyList<LangIdCandidate> Candidates);

/// <summary>Language identification session for a LANGID model.</summary>
public sealed unsafe class LangIdSession : IDisposable
{
    private readonly Model _model;
    private transcribe_langid_session* _session;
    private int _disposed;
    private GCHandle _abortHandle;

    internal LangIdSession(Model model, transcribe_langid_session* session)
    {
        _model = model;
        _session = session;
    }

    public static LangIdSession Create(Model model, int threads = 0)
    {
        ArgumentNullException.ThrowIfNull(model);
        model.ThrowIfDisposed();

        transcribe_langid_session_params p;
        NativeMethods.transcribe_langid_session_params_init(&p);
        p.n_threads = threads;

        transcribe_langid_session* session = null;
        var st = Interop.ToStatus(NativeMethods.transcribe_langid_session_init(model.Handle, &p, &session));
        Interop.Check(st, "create langid session");
        if (session is null)
            throw new TranscribeException(TranscribeStatus.Backend, "create langid session failed: native returned null.");
        return new LangIdSession(model, session);
    }

    public LangIdResult Run(ReadOnlySpan<float> pcm, IReadOnlyList<string>? allowed = null, CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        // Native reads a NULL list as "every label"; the binding contract rejects an explicit empty list.
        if (allowed is { Count: 0 })
            throw new TranscribeException(TranscribeStatus.InvalidArgument, "langid run failed: 'allowed' is empty, pass null for every label (InvalidArgument).");
        _model.EnterCompute("A stream is active on this model; finish or reset it before langid run().");
        InstallAbort(cancellationToken);
        try
        {
            ThrowIfDisposed();
            fixed (float* pPcm = pcm)
            using (var strings = new NativeStrings())
            {
                transcribe_langid_params p;
                NativeMethods.transcribe_langid_params_init(&p);
                p.allowed = strings.AddStringArray(allowed, out var nAllowed);
                p.n_allowed = nAllowed;
                var st = Interop.ToStatus(NativeMethods.transcribe_langid_run(_session, pPcm, pcm.Length, &p));
                Interop.Check(st, "langid run");
                return ReadResult();
            }
        }
        finally
        {
            ClearAbort();
            _model.ExitCompute();
        }
    }

    public LangIdInfo GetInfo()
    {
        ThrowIfDisposed();
        transcribe_langid_info info;
        NativeMethods.transcribe_langid_info_init(&info);
        var st = Interop.ToStatus(NativeMethods.transcribe_langid_get_info(_model.Handle, &info));
        Interop.Check(st, "langid info");
        return new LangIdInfo(info.sample_rate, info.n_labels, info.min_audio_ms, info.max_audio_ms);
    }

    public TranscribeTimings GetTimings()
    {
        ThrowIfDisposed();
        transcribe_timings t;
        NativeMethods.transcribe_timings_init(&t);
        var st = Interop.ToStatus(NativeMethods.transcribe_langid_get_timings(_session, &t));
        Interop.Check(st, "langid timings");
        return new TranscribeTimings(t.load_ms, t.mel_ms, t.encode_ms, t.decode_ms);
    }

    private LangIdResult ReadResult()
    {
        transcribe_langid_result r;
        NativeMethods.transcribe_langid_result_init(&r);
        var st = Interop.ToStatus(NativeMethods.transcribe_langid_get_result(_session, &r));
        Interop.Check(st, "langid get result");

        var candidates = new List<LangIdCandidate>(Math.Max(0, r.n_candidates));
        for (var i = 0; i < r.n_candidates; i++)
        {
            transcribe_langid_candidate c;
            NativeMethods.transcribe_langid_candidate_init(&c);
            var cst = Interop.ToStatus(NativeMethods.transcribe_langid_get_candidate(_session, i, &c));
            if (cst != TranscribeStatus.Ok) continue;
            candidates.Add(new LangIdCandidate(c.index, Interop.PtrToStringUTF8(c.code), Interop.PtrToStringUTF8(c.name), c.p, c.logit));
        }

        return new LangIdResult(r.n_candidates, r.allowed_mass, candidates);
    }

    private void InstallAbort(CancellationToken token)
    {
        ClearAbort();
        if (!token.CanBeCanceled) return;
        var state = new AbortState(token);
        _abortHandle = GCHandle.Alloc(state);
        NativeMethods.transcribe_langid_set_abort_callback(_session, &AbortCallback, (void*)GCHandle.ToIntPtr(_abortHandle));
    }

    private void ClearAbort()
    {
        if (_session is not null)
            NativeMethods.transcribe_langid_set_abort_callback(_session, null, null);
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
                NativeMethods.transcribe_langid_session_free(_session);
                _session = null;
            }
        }
        GC.SuppressFinalize(this);
    }
}
