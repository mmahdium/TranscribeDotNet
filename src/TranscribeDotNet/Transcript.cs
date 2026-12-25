namespace TranscribeDotNet;

/// <summary>Result of a transcription run.</summary>
public sealed record Transcript
{
    public required string Text { get; init; }
    public required string RawText { get; init; }
    public string? DetectedLanguage { get; init; }
    public required TranscribeTimestampKind TimestampKind { get; init; }
    public required IReadOnlyList<Segment> Segments { get; init; }
    public required IReadOnlyList<Word> Words { get; init; }
    public required IReadOnlyList<Token> Tokens { get; init; }
    public required IReadOnlyList<SpeakerSegment> SpeakerSegments { get; init; }
    public required TranscribeTimings Timings { get; init; }
}

/// <summary>A transcript segment.</summary>
public sealed record Segment(
    long StartMs,
    long EndMs,
    int FirstWord,
    int WordCount,
    int FirstToken,
    int TokenCount,
    string Text,
    int SpeakerId);

/// <summary>A word-aligned token group.</summary>
public sealed record Word(
    long StartMs,
    long EndMs,
    int SegmentIndex,
    int FirstToken,
    int TokenCount,
    string Text);

/// <summary>A decoded token.</summary>
public sealed record Token(
    int Id,
    float Probability,
    long StartMs,
    long EndMs,
    int SegmentIndex,
    int WordIndex,
    string Text);

/// <summary>A speaker-attributed time range.</summary>
public sealed record SpeakerSegment(
    long StartMs,
    long EndMs,
    int SpeakerId,
    float Confidence);

/// <summary>Timing counters (milliseconds).</summary>
public readonly record struct TranscribeTimings(
    float LoadMs,
    float MelMs,
    float EncodeMs,
    float DecodeMs);

/// <summary>Effective per-session limits.</summary>
public readonly record struct SessionLimits(
    int EffectiveContextTokens,
    long EffectiveMaxAudioMs,
    long MaxKvBytes);

/// <summary>UI-facing streaming text snapshot.</summary>
public sealed record StreamText(
    string FullText,
    ulong FullTextBytes,
    string CommittedText,
    ulong CommittedTextBytes,
    string TentativeText,
    ulong TentativeTextBytes,
    ulong RawTentativeStartBytes);

/// <summary>Per-feed/finalize stream update metadata.</summary>
public sealed record StreamUpdate(
    bool ResultChanged,
    bool IsFinal,
    int Revision,
    long InputReceivedMs,
    long AudioCommittedMs,
    long BufferedMs,
    bool CommittedChanged,
    bool TentativeChanged);
