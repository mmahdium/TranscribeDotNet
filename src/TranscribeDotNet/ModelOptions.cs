namespace TranscribeDotNet;

public sealed class ModelOptions
{
    public TranscribeBackend Backend { get; set; } = TranscribeBackend.Auto;

    /// <summary>Compute device index from <see cref="TranscribeRuntime.GetDevices()"/>. Null uses the library default.</summary>
    public int? DeviceIndex { get; set; }

    public bool NoMmap { get; set; }
    public bool MetadataOnly { get; set; }
}

public sealed class SessionOptions
{
    public int Threads { get; set; }
    public TranscribeKvType KvType { get; set; } = TranscribeKvType.Auto;
    public int ContextTokens { get; set; }
}

public sealed class RunOptions
{
    public TranscribeTask Task { get; set; } = TranscribeTask.Transcribe;
    public TranscribeTimestampKind Timestamps { get; set; } = TranscribeTimestampKind.Auto;
    public TranscribePncMode Pnc { get; set; } = TranscribePncMode.Default;
    public TranscribeItnMode Itn { get; set; } = TranscribeItnMode.Default;
    public TranscribeDiarizeMode Diarize { get; set; } = TranscribeDiarizeMode.Default;
    public TranscribeTranscriptStyle TranscriptStyle { get; set; } = TranscribeTranscriptStyle.Default;
    public string? Language { get; set; }
    public string? TargetLanguage { get; set; }
    public bool KeepSpecialTags { get; set; }
    public int SpeculativeDrafts { get; set; } = -1;
    public string? Prompt { get; set; }
    public string? Prefix { get; set; }
    public IReadOnlyList<string>? Vocabulary { get; set; }
    public RunExtension? Extension { get; set; }
    public CancellationToken CancellationToken { get; set; }
}

public sealed class StreamOptions
{
    public TranscribeStreamCommitPolicy CommitPolicy { get; set; } = TranscribeStreamCommitPolicy.Auto;
    public uint StablePrefixAgreement { get; set; }
    public StreamExtension? Extension { get; set; }
}

public sealed class DiarizeRunOptions
{
    public DiarizeExtension? Extension { get; set; }
    public CancellationToken CancellationToken { get; set; }
}
