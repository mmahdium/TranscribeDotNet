using System.Runtime.InteropServices;
using TranscribeDotNet.Native;

namespace TranscribeDotNet;

/// <summary>A single-threaded ASR session bound to a <see cref="Model"/>.</summary>
public sealed unsafe class Session : IDisposable
{
    private transcribe_session* _session;
    private int _disposed;
    private GCHandle _abortHandle;

    internal Session(Model model, transcribe_session* session)
    {
        Model = model;
        _session = session;
    }

    public Model Model { get; }

    public bool WasAborted
    {
        get
        {
            ThrowIfDisposed();
            return NativeMethods.transcribe_was_aborted(_session) != 0;
        }
    }

    public bool WasTruncated
    {
        get
        {
            ThrowIfDisposed();
            return NativeMethods.transcribe_was_truncated(_session) != 0;
        }
    }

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
        return ReadTimings();
    }

    // No disposed check: an in-flight run reads its result while a concurrent Dispose waits for the gate.
    private TranscribeTimings ReadTimings()
    {
        transcribe_timings t;
        NativeMethods.transcribe_timings_init(&t);
        var st = Interop.ToStatus(NativeMethods.transcribe_get_timings(_session, &t));
        Interop.Check(st, "get timings");
        return new TranscribeTimings(t.load_ms, t.mel_ms, t.encode_ms, t.decode_ms);
    }

    public void ResetTimings()
    {
        ThrowIfDisposed();
        NativeMethods.transcribe_reset_timings(_session);
    }

    public IReadOnlyList<WhisperChunkTrace> GetWhisperChunkTraces()
    {
        ThrowIfDisposed();
        var n = NativeMethods.transcribe_get_whisper_chunk_count(_session);
        if (n <= 0) return [];
        var list = new List<WhisperChunkTrace>(n);
        for (var i = 0; i < n; i++)
        {
            transcribe_whisper_chunk_trace t;
            NativeMethods.transcribe_whisper_chunk_trace_init(&t);
            var st = Interop.ToStatus(NativeMethods.transcribe_get_whisper_chunk_trace(_session, i, &t));
            Interop.Check(st, "get whisper chunk trace");
            list.Add(new WhisperChunkTrace(t.t0_ms, t.t1_ms, t.temperature_used, t.compression_ratio, t.avg_logprob,
                t.no_speech_prob, t.no_speech_triggered != 0, t.n_fallbacks));
        }

        return list;
    }

    /// <summary>Runs transcription on 16 kHz mono float32 PCM in [-1, 1].</summary>
    public Transcript Run(ReadOnlySpan<float> pcm, RunOptions? options = null)
    {
        ThrowIfDisposed();
        options ??= new RunOptions();

        Model.EnterCompute("A stream is active on this model; finish or reset it before run().");
        try
        {
            ThrowIfDisposed(); // disposal may have completed while this call waited for the model gate
            return RunCore(pcm, options);
        }
        finally
        {
            Model.ExitCompute();
        }
    }

    /// <summary>Runs transcription on a background thread. Cancellation is bridged via the native abort callback.</summary>
    public Task<Transcript> RunAsync(float[] pcm, RunOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(pcm);
        options ??= new RunOptions();
        return Task.Run(() => Run(pcm, options), options.CancellationToken);
    }

    /// <summary>Runs transcription for multiple utterances in one call.</summary>
    public IReadOnlyList<BatchResult> RunBatch(IReadOnlyList<float[]> utterances, RunOptions? options = null)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(utterances);
        options ??= new RunOptions();
        if (utterances.Count == 0)
            throw new ArgumentException("At least one utterance is required.", nameof(utterances));

        Model.EnterCompute("A stream is active on this model; finish or reset it before runBatch().");
        try
        {
            ThrowIfDisposed();
            return RunBatchCore(utterances, options);
        }
        finally
        {
            Model.ExitCompute();
        }
    }

    /// <summary>Runs batch transcription on a background thread. Cancellation is bridged via the native abort callback.</summary>
    public Task<IReadOnlyList<BatchResult>> RunBatchAsync(IReadOnlyList<float[]> utterances, RunOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(utterances);
        options ??= new RunOptions();
        return Task.Run(() => RunBatch(utterances, options), options.CancellationToken);
    }

    /// <summary>Starts a streaming transcription session.</summary>
    public TranscribeStream BeginStream(RunOptions? runOptions = null, StreamOptions? streamOptions = null)
    {
        ThrowIfDisposed();
        runOptions ??= new RunOptions();
        streamOptions ??= new StreamOptions();
        Model.AcquireStreamLease(this);
        try
        {
            BeginStreamNative(runOptions, streamOptions);
            return new TranscribeStream(Model, this);
        }
        catch
        {
            Model.ReleaseStreamLease(this);
            throw;
        }
    }

    internal bool IsDisposed => _disposed != 0;

    internal transcribe_session* Handle
    {
        get
        {
            ThrowIfDisposed();
            return _session;
        }
    }

    private Transcript RunCore(ReadOnlySpan<float> pcm, RunOptions options)
    {
        InstallAbort(options.CancellationToken);
        try
        {
            fixed (float* pPcm = pcm)
                using (var strings = new NativeStrings())
                {
                    var runParams = BuildRunParams(options, strings);
                    transcribe_whisper_run_ext whisperExt = default;
                    GCHandle pinnedPromptTokens = default;
                    try
                    {
                        ApplyRunExtension(options.Extension, ref runParams, strings, &whisperExt,
                            ref pinnedPromptTokens);
                        var st = Interop.ToStatus(NativeMethods.transcribe_run(_session, pPcm, pcm.Length, &runParams));
                        return HandleRunStatus(st, "run");
                    }
                    finally
                    {
                        if (pinnedPromptTokens.IsAllocated) pinnedPromptTokens.Free();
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
                    var arr = utterances[i] ??
                              throw new ArgumentException($"Utterance {i} is null.", nameof(utterances));
                    handles[i] = GCHandle.Alloc(arr, GCHandleType.Pinned);
                    ptrs[i] = handles[i].AddrOfPinnedObject();
                    lengths[i] = arr.Length;
                }

                fixed (IntPtr* pPtrs = ptrs)
                fixed (int* pLens = lengths)
                    using (var strings = new NativeStrings())
                    {
                        var runParams = BuildRunParams(options, strings);
                        transcribe_whisper_run_ext whisperExt = default;
                        GCHandle pinnedPromptTokens = default;
                        try
                        {
                            ApplyRunExtension(options.Extension, ref runParams, strings, &whisperExt,
                                ref pinnedPromptTokens);
                            var st = Interop.ToStatus(NativeMethods.transcribe_run_batch(_session, (float**)pPtrs,
                                pLens, utterances.Count, &runParams));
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
                                    itemStatus == TranscribeStatus.OutputTruncated ||
                                    itemStatus == TranscribeStatus.OutputRepetition)
                                {
                                    transcript = ReadBatchTranscript(i);
                                }

                                TranscribeException? error = null;
                                if (itemStatus != TranscribeStatus.Ok)
                                {
                                    try
                                    {
                                        Interop.Check(itemStatus, $"utterance {i}", transcript);
                                    }
                                    catch (TranscribeException ex)
                                    {
                                        error = ex;
                                    }
                                }

                                results.Add(new BatchResult(i, itemStatus, transcript, error));
                            }

                            return results;
                        }
                        finally
                        {
                            if (pinnedPromptTokens.IsAllocated) pinnedPromptTokens.Free();
                        }
                    }
            }
            finally
            {
                for (var i = 0; i < handles.Length; i++)
                    if (handles[i].IsAllocated)
                        handles[i].Free();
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
        using var strings = new NativeStrings();
        var runParams = BuildRunParams(runOptions, strings);
        transcribe_whisper_run_ext whisperExt = default;
        GCHandle pinnedPromptTokens = default;
        try
        {
            ApplyRunExtension(runOptions.Extension, ref runParams, strings, &whisperExt, ref pinnedPromptTokens);

            transcribe_stream_params sp;
            NativeMethods.transcribe_stream_params_init(&sp);
            sp.commit_policy = (transcribe_stream_commit_policy)streamOptions.CommitPolicy;
            sp.stable_prefix_agreement_n = streamOptions.StablePrefixAgreement;
            transcribe_parakeet_stream_ext pExt = default;
            transcribe_parakeet_buffered_stream_ext pbExt = default;
            transcribe_moonshine_streaming_stream_ext mExt = default;
            transcribe_voxtral_realtime_stream_ext vExt = default;
            ApplyStreamExtension(streamOptions.Extension, ref sp, &pExt, &pbExt, &mExt, &vExt);

            var st = Interop.ToStatus(NativeMethods.transcribe_stream_begin(_session, &runParams, &sp));
            Interop.Check(st, "stream begin");
        }
        catch
        {
            ClearAbort();
            throw;
        }
        finally
        {
            if (pinnedPromptTokens.IsAllocated) pinnedPromptTokens.Free();
        }
        // Abort callback stays installed while stream is active; cleared on stream end/dispose.
    }

    internal void EndStream()
    {
        ClearAbort();
        Model.ReleaseStreamLease(this);
    }

    private Transcript HandleRunStatus(TranscribeStatus st, string context)
    {
        if (st == TranscribeStatus.Ok)
            return ReadTranscript();

        if (st == TranscribeStatus.Aborted || st == TranscribeStatus.OutputTruncated ||
            st == TranscribeStatus.OutputRepetition)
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
        var timings = ReadTimings();
        var lang = Interop.PtrToNullableStringUtf8(NativeMethods.transcribe_detected_language(_session));
        return new Transcript
        {
            Text = Interop.PtrToStringUtf8(NativeMethods.transcribe_full_text(_session)),
            RawText = Interop.PtrToStringUtf8(NativeMethods.transcribe_raw_text(_session)),
            DetectedLanguage = lang,
            TimestampKind = (TranscribeTimestampKind)NativeMethods.transcribe_returned_timestamp_kind(_session),
            Segments = segments,
            Words = words,
            Tokens = tokens,
            SpeakerSegments = speakers,
            Timings = timings
        };
    }

    private Transcript? ReadTranscriptSafe()
    {
        try
        {
            return ReadTranscript();
        }
        catch
        {
            return null;
        }
    }

    private Transcript ReadBatchTranscript(int i)
    {
        var segments = ReadBatchSegments(i);
        var words = ReadBatchWords(i);
        var tokens = ReadBatchTokens(i);
        var speakers = ReadBatchSpeakerSegments(i);
        transcribe_timings t;
        NativeMethods.transcribe_timings_init(&t);
        NativeMethods.transcribe_batch_get_timings(_session, i, &t);
        var lang = Interop.PtrToNullableStringUtf8(NativeMethods.transcribe_batch_detected_language(_session, i));
        return new Transcript
        {
            Text = Interop.PtrToStringUtf8(NativeMethods.transcribe_batch_full_text(_session, i)),
            RawText = Interop.PtrToStringUtf8(NativeMethods.transcribe_batch_raw_text(_session, i)),
            DetectedLanguage = lang,
            TimestampKind =
                (TranscribeTimestampKind)NativeMethods.transcribe_batch_returned_timestamp_kind(_session, i),
            Segments = segments,
            Words = words,
            Tokens = tokens,
            SpeakerSegments = speakers,
            Timings = new TranscribeTimings(t.load_ms, t.mel_ms, t.encode_ms, t.decode_ms)
        };
    }

    private IReadOnlyList<Segment> ReadSegments()
    {
        var n = NativeMethods.transcribe_n_segments(_session);
        var list = new List<Segment>(Math.Max(0, n));
        for (var i = 0; i < n; i++)
        {
            transcribe_segment row;
            NativeMethods.transcribe_segment_init(&row);
            NativeMethods.transcribe_get_segment(_session, i, &row);
            list.Add(new Segment(row.t0_ms, row.t1_ms, row.first_word, row.n_words, row.first_token, row.n_tokens,
                Interop.PtrToStringUtf8(row.text), row.speaker_id));
        }

        return list;
    }

    private IReadOnlyList<Word> ReadWords()
    {
        var n = NativeMethods.transcribe_n_words(_session);
        var list = new List<Word>(Math.Max(0, n));
        for (var i = 0; i < n; i++)
        {
            transcribe_word row;
            NativeMethods.transcribe_word_init(&row);
            NativeMethods.transcribe_get_word(_session, i, &row);
            list.Add(new Word(row.t0_ms, row.t1_ms, row.seg_index, row.first_token, row.n_tokens,
                Interop.PtrToStringUtf8(row.text)));
        }

        return list;
    }

    private IReadOnlyList<Token> ReadTokens()
    {
        var n = NativeMethods.transcribe_n_tokens(_session);
        var list = new List<Token>(Math.Max(0, n));
        for (var i = 0; i < n; i++)
        {
            transcribe_token row;
            NativeMethods.transcribe_token_init(&row);
            NativeMethods.transcribe_get_token(_session, i, &row);
            list.Add(new Token(row.id, row.p, row.t0_ms, row.t1_ms, row.seg_index, row.word_index,
                Interop.PtrToStringUtf8(row.text)));
        }

        return list;
    }

    private IReadOnlyList<SpeakerSegment> ReadSpeakerSegments()
    {
        var n = NativeMethods.transcribe_n_speaker_segments(_session);
        var list = new List<SpeakerSegment>(Math.Max(0, n));
        for (var i = 0; i < n; i++)
        {
            transcribe_speaker_segment row;
            NativeMethods.transcribe_speaker_segment_init(&row);
            NativeMethods.transcribe_get_speaker_segment(_session, i, &row);
            list.Add(new SpeakerSegment(row.t0_ms, row.t1_ms, row.speaker_id, row.p));
        }

        return list;
    }

    private IReadOnlyList<Segment> ReadBatchSegments(int idx)
    {
        var n = NativeMethods.transcribe_batch_n_segments(_session, idx);
        var list = new List<Segment>(Math.Max(0, n));
        for (var i = 0; i < n; i++)
        {
            transcribe_segment row;
            NativeMethods.transcribe_segment_init(&row);
            NativeMethods.transcribe_batch_get_segment(_session, idx, i, &row);
            list.Add(new Segment(row.t0_ms, row.t1_ms, row.first_word, row.n_words, row.first_token, row.n_tokens,
                Interop.PtrToStringUtf8(row.text), row.speaker_id));
        }

        return list;
    }

    private IReadOnlyList<Word> ReadBatchWords(int idx)
    {
        var n = NativeMethods.transcribe_batch_n_words(_session, idx);
        var list = new List<Word>(Math.Max(0, n));
        for (var i = 0; i < n; i++)
        {
            transcribe_word row;
            NativeMethods.transcribe_word_init(&row);
            NativeMethods.transcribe_batch_get_word(_session, idx, i, &row);
            list.Add(new Word(row.t0_ms, row.t1_ms, row.seg_index, row.first_token, row.n_tokens,
                Interop.PtrToStringUtf8(row.text)));
        }

        return list;
    }

    private IReadOnlyList<Token> ReadBatchTokens(int idx)
    {
        var n = NativeMethods.transcribe_batch_n_tokens(_session, idx);
        var list = new List<Token>(Math.Max(0, n));
        for (var i = 0; i < n; i++)
        {
            transcribe_token row;
            NativeMethods.transcribe_token_init(&row);
            NativeMethods.transcribe_batch_get_token(_session, idx, i, &row);
            list.Add(new Token(row.id, row.p, row.t0_ms, row.t1_ms, row.seg_index, row.word_index,
                Interop.PtrToStringUtf8(row.text)));
        }

        return list;
    }

    private IReadOnlyList<SpeakerSegment> ReadBatchSpeakerSegments(int idx)
    {
        var n = NativeMethods.transcribe_batch_n_speaker_segments(_session, idx);
        var list = new List<SpeakerSegment>(Math.Max(0, n));
        for (var i = 0; i < n; i++)
        {
            transcribe_speaker_segment row;
            NativeMethods.transcribe_speaker_segment_init(&row);
            NativeMethods.transcribe_batch_get_speaker_segment(_session, idx, i, &row);
            list.Add(new SpeakerSegment(row.t0_ms, row.t1_ms, row.speaker_id, row.p));
        }

        return list;
    }

    private static transcribe_run_params BuildRunParams(RunOptions options, NativeStrings strings)
    {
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

        p.language = strings.AddString(options.Language);
        p.target_language = strings.AddString(options.TargetLanguage);
        p.prompt = strings.AddString(options.Prompt);
        p.prefix = strings.AddString(options.Prefix);
        p.vocabulary = strings.AddStringArray(options.Vocabulary, out var nVocab);
        p.n_vocabulary = nVocab;
        return p;
    }

    private static void ApplyRunExtension(RunExtension? ext, ref transcribe_run_params p, NativeStrings strings,
        transcribe_whisper_run_ext* whisper, ref GCHandle pinnedPromptTokens)
    {
        if (ext is null) return;
        if (ext is WhisperRunExtension w)
        {
            NativeMethods.transcribe_whisper_run_ext_init(whisper);
            if (w.InitialPrompt is not null) whisper->initial_prompt = strings.AddString(w.InitialPrompt);
            if (w.PromptTokens is { Length: > 0 } pt)
            {
                pinnedPromptTokens = GCHandle.Alloc(pt, GCHandleType.Pinned);
                whisper->prompt_tokens = (int*)pinnedPromptTokens.AddrOfPinnedObject();
                whisper->n_prompt_tokens = (nuint)pt.Length;
            }

            whisper->prompt_condition = (transcribe_whisper_prompt_condition)w.PromptCondition;
            if (w.ConditionOnPrevTokens.HasValue)
                whisper->condition_on_prev_tokens = (byte)(w.ConditionOnPrevTokens.Value ? 1 : 0);
            if (w.MaxPrevContextTokens.HasValue) whisper->max_prev_context_tokens = w.MaxPrevContextTokens.Value;
            if (w.Temperature.HasValue) whisper->temperature = w.Temperature.Value;
            if (w.TemperatureInc.HasValue) whisper->temperature_inc = w.TemperatureInc.Value;
            if (w.CompressionRatioThreshold.HasValue)
                whisper->compression_ratio_thold = w.CompressionRatioThreshold.Value;
            if (w.LogprobThreshold.HasValue) whisper->logprob_thold = w.LogprobThreshold.Value;
            if (w.NoSpeechThreshold.HasValue) whisper->no_speech_thold = w.NoSpeechThreshold.Value;
            if (w.Seed.HasValue) whisper->seed = w.Seed.Value;
            if (w.MaxInitialTimestamp.HasValue) whisper->max_initial_timestamp = w.MaxInitialTimestamp.Value;
            p.family = &whisper->ext;
            return;
        }

        throw new NotSupportedException($"Run extension type '{ext.GetType().Name}' is not supported.");
    }

    private static void ApplyStreamExtension(StreamExtension? ext, ref transcribe_stream_params p,
        transcribe_parakeet_stream_ext* parakeet, transcribe_parakeet_buffered_stream_ext* parakeetBuffered,
        transcribe_moonshine_streaming_stream_ext* moonshine, transcribe_voxtral_realtime_stream_ext* voxtral)
    {
        if (ext is null) return;
        switch (ext)
        {
            case ParakeetStreamExtension x:
                NativeMethods.transcribe_parakeet_stream_ext_init(parakeet);
                parakeet->att_context_right = x.AttContextRight;
                p.family = &parakeet->ext;
                return;
            case ParakeetBufferedStreamExtension x:
                NativeMethods.transcribe_parakeet_buffered_stream_ext_init(parakeetBuffered);
                parakeetBuffered->left_ms = x.LeftMs;
                parakeetBuffered->chunk_ms = x.ChunkMs;
                parakeetBuffered->right_ms = x.RightMs;
                p.family = &parakeetBuffered->ext;
                return;
            case MoonshineStreamingExtension x:
                NativeMethods.transcribe_moonshine_streaming_stream_ext_init(moonshine);
                moonshine->min_decode_interval_ms = x.MinDecodeIntervalMs;
                p.family = &moonshine->ext;
                return;
            case VoxtralRealtimeStreamExtension x:
                NativeMethods.transcribe_voxtral_realtime_stream_ext_init(voxtral);
                voxtral->num_delay_tokens = x.NumDelayTokens;
                voxtral->min_decode_interval_ms = x.MinDecodeIntervalMs;
                p.family = &voxtral->ext;
                return;
            default:
                throw new NotSupportedException($"Stream extension type '{ext.GetType().Name}' is not supported.");
        }
    }

    private void InstallAbort(CancellationToken token)
    {
        ClearAbort();
        if (!token.CanBeCanceled) return;
        _abortHandle = GCHandle.Alloc(token);
        NativeMethods.transcribe_set_abort_callback(_session, &Interop.AbortCallback,
            (void*)GCHandle.ToIntPtr(_abortHandle));
    }

    private void ClearAbort()
    {
        if (_session is not null)
            NativeMethods.transcribe_set_abort_callback(_session, null, null);
        if (_abortHandle.IsAllocated)
            _abortHandle.Free();
    }

    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(_disposed != 0, this);

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        lock (Model.Gate) // waits for an in-flight run: freeing the native session under it crashes
        {
            ClearAbort();
            Model.ReleaseStreamLease(this); // ends a stream this session still holds
            if (_session is not null)
            {
                NativeMethods.transcribe_session_free(_session);
                _session = null;
            }
        }
    }
}

/// <summary>Per-utterance batch result.</summary>
public sealed record BatchResult(int Index, TranscribeStatus Status, Transcript? Transcript, TranscribeException? Error)
{
    public bool IsSuccess => Status == TranscribeStatus.Ok && Error is null;
}