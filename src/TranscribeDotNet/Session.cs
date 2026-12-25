using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using TranscribeDotNet.Native;

namespace TranscribeDotNet;

/// <summary>A single-threaded ASR session bound to a <see cref="Model"/>.</summary>
public sealed unsafe class Session : IDisposable
{
    private readonly Model _model;
    private transcribe_session* _session;
    private int _disposed;
    private GCHandle _abortHandle;

    internal Session(Model model, transcribe_session* session)
    {
        _model = model;
        _session = session;
    }

    public Model Model => _model;

    public bool WasAborted { get { ThrowIfDisposed(); return NativeMethods.transcribe_was_aborted(_session) != 0; } }
    public bool WasTruncated { get { ThrowIfDisposed(); return NativeMethods.transcribe_was_truncated(_session) != 0; } }

    public SessionLimits GetLimits()
    {
        ThrowIfDisposed();
        transcribe_session_limits lim;
        NativeMethods.transcribe_session_limits_init(&lim);
        var st = Interop.ToStatus(NativeMethods.transcribe_session_get_limits(_session, &lim));
        Interop.Check(st, "get session limits");
        return new SessionLimits(lim.effective_n_ctx, lim.effective_max_audio_ms, lim.max_kv_bytes);
    }

    public TranscribeTimings GetTimings()
    {
        ThrowIfDisposed();
        transcribe_timings t;
        NativeMethods.transcribe_timings_init(&t);
        var st = Interop.ToStatus(NativeMethods.transcribe_get_timings(_session, &t));
        Interop.Check(st, "get timings");
        return new TranscribeTimings(t.load_ms, t.mel_ms, t.encode_ms, t.decode_ms);
    }

    public void ResetTimings() { ThrowIfDisposed(); NativeMethods.transcribe_reset_timings(_session); }

    /// <summary>Runs transcription on 16 kHz mono float32 PCM in [-1, 1].</summary>
    public Transcript Run(ReadOnlySpan<float> pcm, RunOptions? options = null)
    {
        ThrowIfDisposed();
        options ??= new RunOptions();

        _model.EnterCompute("A stream is active on this model; finish or reset it before run().");
        try
        {
            return RunCore(pcm, options);
        }
        finally
        {
            _model.ExitCompute();
        }
    }

    /// <summary>Runs transcription for multiple utterances in one call.</summary>
    public IReadOnlyList<BatchResult> RunBatch(IReadOnlyList<float[]> utterances, RunOptions? options = null)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(utterances);
        options ??= new RunOptions();
        if (utterances.Count == 0) throw new ArgumentException("At least one utterance is required.", nameof(utterances));

        _model.EnterCompute("A stream is active on this model; finish or reset it before runBatch().");
        try
        {
            return RunBatchCore(utterances, options);
        }
        finally
        {
            _model.ExitCompute();
        }
    }

    /// <summary>Starts a streaming transcription session.</summary>
    public TranscribeStream BeginStream(RunOptions? runOptions = null, StreamOptions? streamOptions = null)
    {
        ThrowIfDisposed();
        runOptions ??= new RunOptions();
        streamOptions ??= new StreamOptions();
        _model.AcquireStreamLease();
        try
        {
            BeginStreamNative(runOptions, streamOptions);
            return new TranscribeStream(_model, this, _session);
        }
        catch
        {
            _model.ReleaseStreamLease();
            throw;
        }
    }

    internal transcribe_session* Handle
    {
        get { ThrowIfDisposed(); return _session; }
    }

    private Transcript RunCore(ReadOnlySpan<float> pcm, RunOptions options)
    {
        InstallAbort(options.CancellationToken);
        try
        {
            fixed (float* pPcm = pcm)
            {
                var runParams = BuildRunParams(options, out var strings);
                try
                {
                    var st = Interop.ToStatus(NativeMethods.transcribe_run(_session, pPcm, pcm.Length, &runParams));
                    return HandleRunStatus(st, "run");
                }
                finally
                {
                    FreeStrings(strings);
                }
            }
        }
        finally
        {
            ClearAbort();
        }
    }

    private IReadOnlyList<BatchResult> RunBatchCore(IReadOnlyList<float[]> utterances, RunOptions options)
    {
        InstallAbort(options.CancellationToken);
        try
        {
            var handles = new GCHandle[utterances.Count];
            var ptrs = new IntPtr[utterances.Count];
            var lengths = new int[utterances.Count];
            try
            {
                for (var i = 0; i < utterances.Count; i++)
                {
                    var arr = utterances[i] ?? throw new ArgumentException($"Utterance {i} is null.", nameof(utterances));
                    handles[i] = GCHandle.Alloc(arr, GCHandleType.Pinned);
                    ptrs[i] = handles[i].AddrOfPinnedObject();
                    lengths[i] = arr.Length;
                }

                fixed (IntPtr* pPtrs = ptrs)
                fixed (int* pLens = lengths)
                {
                    var runParams = BuildRunParams(options, out var strings);
                    try
                    {
                        var st = Interop.ToStatus(NativeMethods.transcribe_run_batch(_session, (float**)pPtrs, pLens, utterances.Count, &runParams));
                        // Whole-batch failure (not per-utterance): throw.
                        if (st != TranscribeStatus.Ok && st != TranscribeStatus.Aborted)
                            Interop.Check(st, "run batch");

                        var n = NativeMethods.transcribe_batch_n_results(_session);
                        var results = new List<BatchResult>(n);
                        for (var i = 0; i < n; i++)
                        {
                            var itemStatus = Interop.ToStatus(NativeMethods.transcribe_batch_status(_session, i));
                            Transcript? transcript = null;
                            if (itemStatus == TranscribeStatus.Ok || itemStatus == TranscribeStatus.Aborted ||
                                itemStatus == TranscribeStatus.OutputTruncated || itemStatus == TranscribeStatus.OutputRepetition)
                            {
                                transcript = ReadBatchTranscript(i);
                            }

                            TranscribeException? error = null;
                            if (itemStatus != TranscribeStatus.Ok)
                            {
                                try { Interop.Check(itemStatus, $"utterance {i}", transcript); }
                                catch (TranscribeException ex) { error = ex; }
                            }
                            results.Add(new BatchResult(i, itemStatus, transcript, error));
                        }
                        return results;
                    }
                    finally
                    {
                        FreeStrings(strings);
                    }
                }
            }
            finally
            {
                for (var i = 0; i < handles.Length; i++)
                    if (handles[i].IsAllocated) handles[i].Free();
            }
        }
        finally
        {
            ClearAbort();
        }
    }

    private void BeginStreamNative(RunOptions runOptions, StreamOptions streamOptions)
    {
        InstallAbort(runOptions.CancellationToken);
        var runParams = BuildRunParams(runOptions, out var strings);
        try
        {
            transcribe_stream_params sp;
            NativeMethods.transcribe_stream_params_init(&sp);
            sp.commit_policy = (transcribe_stream_commit_policy)streamOptions.CommitPolicy;
            sp.stable_prefix_agreement_n = streamOptions.StablePrefixAgreement;
            var st = Interop.ToStatus(NativeMethods.transcribe_stream_begin(_session, &runParams, &sp));
            Interop.Check(st, "stream begin");
        }
        catch
        {
            ClearAbort();
            FreeStrings(strings);
            throw;
        }
        // strings/callback stay conceptually irrelevant: native copies params at begin.
        FreeStrings(strings);
        // Keep abort installed while stream is active? The stream can be fed later; callback is per-session.
        // We'll keep it installed and clear on stream dispose/reset/finalize end.
    }

    internal void EndStream()
    {
        ClearAbort();
        _model.ReleaseStreamLease();
    }

    private Transcript HandleRunStatus(TranscribeStatus st, string context)
    {
        if (st == TranscribeStatus.Ok)
            return ReadTranscript();

        if (st == TranscribeStatus.Aborted || st == TranscribeStatus.OutputTruncated || st == TranscribeStatus.OutputRepetition)
        {
            var partial = ReadTranscriptSafe();
            Interop.Check(st, context, partial);
        }

        Interop.Check(st, context);
        return ReadTranscript(); // unreachable
    }

    internal Transcript ReadTranscript()
    {
        var segments = ReadSegments();
        var words = ReadWords();
        var tokens = ReadTokens();
        var speakers = ReadSpeakerSegments();
        var timings = GetTimings();
        var lang = Interop.PtrToNullableStringUTF8(NativeMethods.transcribe_detected_language(_session));
        return new Transcript
        {
            Text = Interop.PtrToStringUTF8(NativeMethods.transcribe_full_text(_session)),
            RawText = Interop.PtrToStringUTF8(NativeMethods.transcribe_raw_text(_session)),
            DetectedLanguage = lang,
            TimestampKind = (TranscribeTimestampKind)NativeMethods.transcribe_returned_timestamp_kind(_session),
            Segments = segments,
            Words = words,
            Tokens = tokens,
            SpeakerSegments = speakers,
            Timings = timings,
        };
    }

    private Transcript? ReadTranscriptSafe()
    {
        try { return ReadTranscript(); } catch { return null; }
    }

    private Transcript ReadBatchTranscript(int i)
    {
        var segments = ReadBatchSegments(i);
        var words = ReadBatchWords(i);
        var tokens = ReadBatchTokens(i);
        var speakers = ReadBatchSpeakerSegments(i);
        transcribe_timings t; NativeMethods.transcribe_timings_init(&t);
        NativeMethods.transcribe_batch_get_timings(_session, i, &t);
        var lang = Interop.PtrToNullableStringUTF8(NativeMethods.transcribe_batch_detected_language(_session, i));
        return new Transcript
        {
            Text = Interop.PtrToStringUTF8(NativeMethods.transcribe_batch_full_text(_session, i)),
            RawText = Interop.PtrToStringUTF8(NativeMethods.transcribe_batch_raw_text(_session, i)),
            DetectedLanguage = lang,
            TimestampKind = (TranscribeTimestampKind)NativeMethods.transcribe_batch_returned_timestamp_kind(_session, i),
            Segments = segments,
            Words = words,
            Tokens = tokens,
            SpeakerSegments = speakers,
            Timings = new TranscribeTimings(t.load_ms, t.mel_ms, t.encode_ms, t.decode_ms),
        };
    }

    private IReadOnlyList<Segment> ReadSegments()
    {
        var n = NativeMethods.transcribe_n_segments(_session);
        var list = new List<Segment>(Math.Max(0, n));
        for (var i = 0; i < n; i++)
        {
            transcribe_segment row; NativeMethods.transcribe_segment_init(&row);
            NativeMethods.transcribe_get_segment(_session, i, &row);
            list.Add(new Segment(row.t0_ms, row.t1_ms, row.first_word, row.n_words, row.first_token, row.n_tokens, Interop.PtrToStringUTF8(row.text), row.speaker_id));
        }
        return list;
    }

    private IReadOnlyList<Word> ReadWords()
    {
        var n = NativeMethods.transcribe_n_words(_session);
        var list = new List<Word>(Math.Max(0, n));
        for (var i = 0; i < n; i++)
        {
            transcribe_word row; NativeMethods.transcribe_word_init(&row);
            NativeMethods.transcribe_get_word(_session, i, &row);
            list.Add(new Word(row.t0_ms, row.t1_ms, row.seg_index, row.first_token, row.n_tokens, Interop.PtrToStringUTF8(row.text)));
        }
        return list;
    }

    private IReadOnlyList<Token> ReadTokens()
    {
        var n = NativeMethods.transcribe_n_tokens(_session);
        var list = new List<Token>(Math.Max(0, n));
        for (var i = 0; i < n; i++)
        {
            transcribe_token row; NativeMethods.transcribe_token_init(&row);
            NativeMethods.transcribe_get_token(_session, i, &row);
            list.Add(new Token(row.id, row.p, row.t0_ms, row.t1_ms, row.seg_index, row.word_index, Interop.PtrToStringUTF8(row.text)));
        }
        return list;
    }

    private IReadOnlyList<SpeakerSegment> ReadSpeakerSegments()
    {
        var n = NativeMethods.transcribe_n_speaker_segments(_session);
        var list = new List<SpeakerSegment>(Math.Max(0, n));
        for (var i = 0; i < n; i++)
        {
            transcribe_speaker_segment row; NativeMethods.transcribe_speaker_segment_init(&row);
            NativeMethods.transcribe_get_speaker_segment(_session, i, &row);
            list.Add(new SpeakerSegment(row.t0_ms, row.t1_ms, row.speaker_id, row.p));
        }
        return list;
    }

    private IReadOnlyList<Segment> ReadBatchSegments(int idx)
    {
        var n = NativeMethods.transcribe_batch_n_segments(_session, idx);
        var list = new List<Segment>(Math.Max(0, n));
        for (var i = 0; i < n; i++) { transcribe_segment row; NativeMethods.transcribe_segment_init(&row); NativeMethods.transcribe_batch_get_segment(_session, idx, i, &row); list.Add(new Segment(row.t0_ms, row.t1_ms, row.first_word, row.n_words, row.first_token, row.n_tokens, Interop.PtrToStringUTF8(row.text), row.speaker_id)); }
        return list;
    }
    private IReadOnlyList<Word> ReadBatchWords(int idx)
    {
        var n = NativeMethods.transcribe_batch_n_words(_session, idx);
        var list = new List<Word>(Math.Max(0, n));
        for (var i = 0; i < n; i++) { transcribe_word row; NativeMethods.transcribe_word_init(&row); NativeMethods.transcribe_batch_get_word(_session, idx, i, &row); list.Add(new Word(row.t0_ms, row.t1_ms, row.seg_index, row.first_token, row.n_tokens, Interop.PtrToStringUTF8(row.text))); }
        return list;
    }
    private IReadOnlyList<Token> ReadBatchTokens(int idx)
    {
        var n = NativeMethods.transcribe_batch_n_tokens(_session, idx);
        var list = new List<Token>(Math.Max(0, n));
        for (var i = 0; i < n; i++) { transcribe_token row; NativeMethods.transcribe_token_init(&row); NativeMethods.transcribe_batch_get_token(_session, idx, i, &row); list.Add(new Token(row.id, row.p, row.t0_ms, row.t1_ms, row.seg_index, row.word_index, Interop.PtrToStringUTF8(row.text))); }
        return list;
    }
    private IReadOnlyList<SpeakerSegment> ReadBatchSpeakerSegments(int idx)
    {
        var n = NativeMethods.transcribe_batch_n_speaker_segments(_session, idx);
        var list = new List<SpeakerSegment>(Math.Max(0, n));
        for (var i = 0; i < n; i++) { transcribe_speaker_segment row; NativeMethods.transcribe_speaker_segment_init(&row); NativeMethods.transcribe_batch_get_speaker_segment(_session, idx, i, &row); list.Add(new SpeakerSegment(row.t0_ms, row.t1_ms, row.speaker_id, row.p)); }
        return list;
    }

    private static transcribe_run_params BuildRunParams(RunOptions options, out List<IntPtr> strings)
    {
        strings = new List<IntPtr>(4);
        transcribe_run_params p;
        NativeMethods.transcribe_run_params_init(&p);
        p.task = (transcribe_task)options.Task;
        p.timestamps = (transcribe_timestamp_kind)options.Timestamps;
        p.pnc = (transcribe_pnc_mode)options.Pnc;
        p.itn = (transcribe_itn_mode)options.Itn;
        p.diarize = (transcribe_diarize_mode)options.Diarize;
        p.transcript_style = (transcribe_transcript_style)options.TranscriptStyle;
        p.keep_special_tags = (byte)(options.KeepSpecialTags ? 1 : 0);
        p.spec_k_drafts = options.SpeculativeDrafts;

        if (options.Language is not null) { var ptr = Interop.StringToUtf8(options.Language); strings.Add(ptr); p.language = (sbyte*)ptr; }
        if (options.TargetLanguage is not null) { var ptr = Interop.StringToUtf8(options.TargetLanguage); strings.Add(ptr); p.target_language = (sbyte*)ptr; }
        if (options.Prompt is not null) { var ptr = Interop.StringToUtf8(options.Prompt); strings.Add(ptr); p.prompt = (sbyte*)ptr; }
        if (options.Prefix is not null) { var ptr = Interop.StringToUtf8(options.Prefix); strings.Add(ptr); p.prefix = (sbyte*)ptr; }

        // vocabulary omitted for v1 minimal (needs pinned array of pointers). Can be added later.
        return p;
    }

    private static void FreeStrings(List<IntPtr> strings)
    {
        foreach (var s in strings) Interop.FreeUtf8(s);
        strings.Clear();
    }

    private void InstallAbort(CancellationToken token)
    {
        ClearAbort();
        if (!token.CanBeCanceled) return;
        var state = new AbortState(token);
        _abortHandle = GCHandle.Alloc(state);
        NativeMethods.transcribe_set_abort_callback(_session, &AbortCallback, (void*)GCHandle.ToIntPtr(_abortHandle));
    }

    private void ClearAbort()
    {
        if (_session is not null)
            NativeMethods.transcribe_set_abort_callback(_session, null, null);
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
        catch
        {
            // Never throw across native boundary.
        }
        return 0;
    }

    private sealed class AbortState(CancellationToken token) { public CancellationToken Token = token; }

    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(_disposed != 0, this);

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        ClearAbort();
        if (_session is not null)
        {
            NativeMethods.transcribe_session_free(_session);
            _session = null;
        }
        GC.SuppressFinalize(this);
    }
}

/// <summary>Per-utterance batch result.</summary>
public sealed record BatchResult(int Index, TranscribeStatus Status, Transcript? Transcript, TranscribeException? Error)
{
    public bool IsSuccess => Status == TranscribeStatus.Ok && Error is null;
}
