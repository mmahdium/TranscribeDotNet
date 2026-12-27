namespace TranscribeDotNet;

public abstract class RunExtension
{
    private protected RunExtension()
    {
    }
}

public abstract class StreamExtension
{
    private protected StreamExtension()
    {
    }
}

public abstract class DiarizeExtension
{
    private protected DiarizeExtension()
    {
    }
}

public enum WhisperPromptCondition
{
    FirstSegment = 0,
    AllSegments = 1
}

/// <summary>Whisper-family run knobs (initial prompt, conditioning, temperature fallback). Null properties keep native defaults.</summary>
public sealed class WhisperRunExtension : RunExtension
{
    public string? InitialPrompt { get; set; }
    public int[]? PromptTokens { get; set; }
    public WhisperPromptCondition PromptCondition { get; set; } = WhisperPromptCondition.FirstSegment;
    public bool? ConditionOnPrevTokens { get; set; }
    public int? MaxPrevContextTokens { get; set; }
    public float? Temperature { get; set; }
    public float? TemperatureInc { get; set; }
    public float? CompressionRatioThreshold { get; set; }
    public float? LogprobThreshold { get; set; }
    public float? NoSpeechThreshold { get; set; }
    public uint? Seed { get; set; }
    public float? MaxInitialTimestamp { get; set; }
}

/// <summary>Cache-aware Parakeet streaming knob (nemotron-speech-streaming models).</summary>
public sealed class ParakeetStreamExtension : StreamExtension
{
    /// <summary>Right-context lookahead in encoder frames. -1 = model default.</summary>
    public int AttContextRight { get; set; } = -1;
}

/// <summary>Buffered/chunked Parakeet streaming knobs (unified models). Values are milliseconds; -1 = model default.</summary>
public sealed class ParakeetBufferedStreamExtension : StreamExtension
{
    public int LeftMs { get; set; } = -1;
    public int ChunkMs { get; set; } = -1;
    public int RightMs { get; set; } = -1;
}

/// <summary>Moonshine streaming decode-throttle knob.</summary>
public sealed class MoonshineStreamingExtension : StreamExtension
{
    /// <summary>Minimum ms between partial decodes. -1 = family default, 0 = every stable encoder frame.</summary>
    public int MinDecodeIntervalMs { get; set; } = -1;
}

/// <summary>Voxtral Realtime streaming knobs.</summary>
public sealed class VoxtralRealtimeStreamExtension : StreamExtension
{
    /// <summary>Transcription delay in 12.5Hz tokens (80ms each). -1 = model default.</summary>
    public int NumDelayTokens { get; set; } = -1;

    /// <summary>Minimum ms between tentative partial decodes. -1 = family default, 0 = every feed.</summary>
    public int MinDecodeIntervalMs { get; set; } = -1;
}

public enum SortformerPreset
{
    Default = 0,
    VeryHighLatency = 1,
    HighLatency = 2,
    LowLatency = 3
}

/// <summary>Sortformer diarization operating point.</summary>
public sealed class SortformerDiarizeExtension : DiarizeExtension
{
    public SortformerPreset Preset { get; set; } = SortformerPreset.Default;
}

public enum Nemotron3DiarPreset
{
    Default = 0,
    VeryHighLatency = 1,
    LowLatency = 2,
    VeryLowLatency = 3,
    UltraLowLatency = 4
}

/// <summary>Nemotron-3 diarization operating point.</summary>
public sealed class Nemotron3DiarizeExtension : DiarizeExtension
{
    public Nemotron3DiarPreset Preset { get; set; } = Nemotron3DiarPreset.Default;
}

public sealed record WhisperChunkTrace(
    long T0Ms,
    long T1Ms,
    float TemperatureUsed,
    float CompressionRatio,
    float AvgLogprob,
    float NoSpeechProb,
    bool NoSpeechTriggered,
    int Fallbacks);