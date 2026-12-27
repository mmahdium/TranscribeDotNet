using TranscribeDotNet.Native;

namespace TranscribeDotNet;

/// <summary>A loaded transcribe.cpp model.</summary>
public sealed unsafe class Model : IDisposable
{
    private transcribe_model* _model;
    private Session? _streamLease; // session holding the model's single stream lease
    private int _disposed;

    internal Model(transcribe_model* model)
    {
        _model = model;
    }

    internal transcribe_model* Handle
    {
        get
        {
            ObjectDisposedException.ThrowIf(_disposed != 0, this);
            return _model;
        }
    }

    internal Lock Gate { get; } = new();

    /// <summary>Loads a model from a GGUF or supported .bin file.</summary>
    public static Model Load(string path, ModelOptions? options = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        options ??= new ModelOptions();
        if (options.DeviceIndex is < 0)
            throw new ArgumentOutOfRangeException(nameof(options), options.DeviceIndex,
                "DeviceIndex must be null or >= 0.");

        var pathPtr = Interop.StringToUtf8(path);
        try
        {
            transcribe_model_load_params p;
            NativeMethods.transcribe_model_load_params_init(&p);
            p.backend = (transcribe_backend_request)options.Backend;
            p.no_mmap = (byte)(options.NoMmap ? 1 : 0);
            p.metadata_only = (byte)(options.MetadataOnly ? 1 : 0);
            if (options.DeviceIndex is { } deviceIndex)
            {
                var device = NativeMethods.transcribe_device_get(deviceIndex);
                if (device is null)
                    throw new ArgumentException(
                        $"No compute device at index {deviceIndex}. Call TranscribeRuntime.InitBackends() and inspect TranscribeRuntime.GetDevices().",
                        nameof(options));
                p.device = device;
            }

            transcribe_model* model = null;
            var st = Interop.ToStatus(NativeMethods.transcribe_model_load_file((sbyte*)pathPtr, &p, &model));
            Interop.Check(st, $"load model '{path}'");
            if (model is null)
                throw new TranscribeException(TranscribeStatus.Backend,
                    $"load model '{path}' failed: native returned null.");
            return new Model(model);
        }
        finally
        {
            Interop.FreeUtf8(pathPtr);
        }
    }

    /// <summary>Roles served by this model.</summary>
    public TranscribeRoles Roles
    {
        get
        {
            ThrowIfDisposed();
            return (TranscribeRoles)NativeMethods.transcribe_model_roles(_model);
        }
    }

    /// <summary>Architecture name (e.g. "whisper").</summary>
    public string Arch
    {
        get
        {
            ThrowIfDisposed();
            return Interop.PtrToStringUtf8(NativeMethods.transcribe_model_arch_string(_model));
        }
    }

    /// <summary>Variant name (e.g. "large-v3-turbo"), may be empty.</summary>
    public string Variant
    {
        get
        {
            ThrowIfDisposed();
            return Interop.PtrToStringUtf8(NativeMethods.transcribe_model_variant_string(_model));
        }
    }

    /// <summary>Runtime backend bound to this model (e.g. "cpu", "vulkan").</summary>
    public string BackendName
    {
        get
        {
            ThrowIfDisposed();
            return Interop.PtrToStringUtf8(NativeMethods.transcribe_model_backend(_model));
        }
    }

    public bool Supports(TranscribeFeature feature)
    {
        ThrowIfDisposed();
        return NativeMethods.transcribe_model_supports(_model, (transcribe_feature)feature) != 0;
    }

    public Capabilities GetCapabilities()
    {
        ThrowIfDisposed();
        transcribe_capabilities caps;
        NativeMethods.transcribe_capabilities_init(&caps);
        var st = Interop.ToStatus(NativeMethods.transcribe_model_get_capabilities(_model, &caps));
        Interop.Check(st, "get capabilities");

        var languages = new string[Math.Max(0, caps.n_languages)];
        for (var i = 0; i < languages.Length; i++)
            languages[i] = Interop.PtrToStringUtf8(caps.languages[i]);

        var targets = new string[Math.Max(0, caps.n_translate_target_languages)];
        for (var i = 0; i < targets.Length; i++)
            targets[i] = Interop.PtrToStringUtf8(caps.translate_target_languages[i]);

        return new Capabilities(
            NativeSampleRate: caps.native_sample_rate,
            Languages: languages,
            TranslateTargetLanguages: targets,
            MaxTimestampKind: (TranscribeTimestampKind)caps.max_timestamp_kind,
            SupportsLanguageDetect: caps.supports_language_detect != 0,
            SupportsTranslate: caps.supports_translate != 0,
            SupportsStreaming: caps.supports_streaming != 0,
            SupportsSpeculativeDecode: caps.supports_spec_decode != 0,
            MaxAudioMs: caps.max_audio_ms);
    }

    /// <summary>Reads a GGUF string metadata value, or empty string if absent.</summary>
    public string GetMetadata(string key)
    {
        ThrowIfDisposed();
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        var keyPtr = Interop.StringToUtf8(key);
        try
        {
            return Interop.PtrToStringUtf8(NativeMethods.transcribe_model_meta_val_str(_model, (sbyte*)keyPtr));
        }
        finally
        {
            Interop.FreeUtf8(keyPtr);
        }
    }

    public int[] Tokenize(string text)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(text);
        var textPtr = Interop.StringToUtf8(text);
        try
        {
            var capacity = Math.Max(256, text.Length + 16);
            while (true)
            {
                var buffer = new int[capacity];
                fixed (int* p = buffer)
                {
                    var n = NativeMethods.transcribe_tokenize(_model, (sbyte*)textPtr, p, (nuint)capacity);
                    if (n == int.MinValue)
                        throw new TranscribeException(TranscribeStatus.NotImplemented,
                            "Tokenization is not supported for this model.");
                    if (n < 0)
                    {
                        capacity = -n;
                        continue;
                    }

                    if (n == 0) return [];
                    return buffer[..n];
                }
            }
        }
        finally
        {
            Interop.FreeUtf8(textPtr);
        }
    }

    /// <summary>Creates a language-identification session for this model.</summary>
    public LangIdSession CreateLangIdSession(int threads = 0) => LangIdSession.Create(this, threads);

    /// <summary>Creates a diarization session for this model.</summary>
    public DiarizeSession CreateDiarizeSession(int threads = 0) => DiarizeSession.Create(this, threads);

    /// <summary>Creates a VAD session for this model.</summary>
    public VadSession CreateVadSession(int threads = 0) => VadSession.Create(this, threads);

    /// <summary>Creates a turn-detection session for this model.</summary>
    public TurnSession CreateTurnSession(int threads = 0) => TurnSession.Create(this, threads);

    /// <summary>Creates an ASR session for this model.</summary>
    public Session CreateSession(SessionOptions? options = null)
    {
        ThrowIfDisposed();
        options ??= new SessionOptions();

        transcribe_session_params p;
        NativeMethods.transcribe_session_params_init(&p);
        p.n_threads = options.Threads;
        p.kv_type = (transcribe_kv_type)options.KvType;
        p.n_ctx = options.ContextTokens;

        transcribe_session* session = null;
        var st = Interop.ToStatus(NativeMethods.transcribe_session_init(_model, &p, &session));
        Interop.Check(st, "create session");
        if (session is null)
            throw new TranscribeException(TranscribeStatus.Backend, "create session failed: native returned null.");
        return new Session(this, session);
    }

    internal void EnterCompute(string busyMessage)
    {
        EnterGate();
        if (_streamLease is not null)
        {
            Gate.Exit();
            throw new TranscribeBusyException(busyMessage);
        }
    }

    internal void EnterStreamCompute() => EnterGate();

    internal void ExitCompute() => Gate.Exit();

    internal void AcquireStreamLease(Session session)
    {
        EnterGate();
        if (_streamLease is not null)
        {
            Gate.Exit();
            throw new TranscribeBusyException(
                "A stream is already active on this model; finish or reset it before starting another.");
        }

        _streamLease = session;
        Gate.Exit();
    }

    internal void ReleaseStreamLease(Session session)
    {
        lock (Gate)
        {
            if (ReferenceEquals(_streamLease, session))
                _streamLease = null;
        }
    }

    // Compute on a disposed model would use freed native memory.
    private void EnterGate()
    {
        Gate.Enter();
        if (_disposed == 0) return;
        Gate.Exit();
        throw new ObjectDisposedException(nameof(Model));
    }

    public bool AcceptsExtension(TranscribeExtensionSlot slot, uint kind)
    {
        ThrowIfDisposed();
        return NativeMethods.transcribe_model_accepts_ext_kind(_model, (transcribe_ext_slot)slot, kind) != 0;
    }

    public TranscribeDeviceInfo? GetDevice()
    {
        ThrowIfDisposed();
        var handle = NativeMethods.transcribe_model_device(_model);
        if (handle is null) return null;
        transcribe_device_info info;
        NativeMethods.transcribe_device_info_init(&info);
        var st = Interop.ToStatus(NativeMethods.transcribe_device_get_info(handle, &info));
        Interop.Check(st, "get model device");
        return new TranscribeDeviceInfo(-1, Interop.PtrToStringUtf8(info.name),
            Interop.PtrToStringUtf8(info.description), Interop.PtrToStringUtf8(info.kind),
            Interop.PtrToNullableStringUtf8(info.device_id), Interop.PtrToNullableStringUtf8(info.device_uuid),
            info.memory_total, info.memory_free, (TranscribeDeviceType)info.device_type);
    }

    public string LangIdLabelCode(int index)
    {
        ThrowIfDisposed();
        return Interop.PtrToStringUtf8(NativeMethods.transcribe_langid_label_code(_model, index));
    }

    public string LangIdLabelName(int index)
    {
        ThrowIfDisposed();
        return Interop.PtrToStringUtf8(NativeMethods.transcribe_langid_label_name(_model, index));
    }

    public int LangIdLabelIndex(string code)
    {
        ThrowIfDisposed();
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        var ptr = Interop.StringToUtf8(code);
        try
        {
            return NativeMethods.transcribe_langid_label_index(_model, (sbyte*)ptr);
        }
        finally
        {
            Interop.FreeUtf8(ptr);
        }
    }

    internal void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(_disposed != 0, this);

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        lock (Gate)
        {
            // shortcut: disposing while in use is caller error; native contract requires no derived sessions in use.
            if (_model is not null)
            {
                NativeMethods.transcribe_model_free(_model);
                _model = null;
            }
        }

        GC.SuppressFinalize(this);
    }
}

/// <summary>Model capabilities.</summary>
public sealed record Capabilities(
    int NativeSampleRate,
    IReadOnlyList<string> Languages,
    IReadOnlyList<string> TranslateTargetLanguages,
    TranscribeTimestampKind MaxTimestampKind,
    bool SupportsLanguageDetect,
    bool SupportsTranslate,
    bool SupportsStreaming,
    bool SupportsSpeculativeDecode,
    long MaxAudioMs);