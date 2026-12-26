namespace TranscribeDotNet;

public enum TranscribeBackend
{
    Auto = 0,
    Cpu = 1,
    Metal = 2,
    Vulkan = 3,
    CpuAccel = 4,
    Cuda = 5,
    Rocm = 6,
}

public enum TranscribeTask
{
    Transcribe = 0,
    Translate = 1,
    Instruct = 2,
}

public enum TranscribeTimestampKind
{
    None = 0,
    Auto = 1,
    Segment = 2,
    Word = 3,
    Token = 4,
}

public enum TranscribeKvType
{
    Auto = 0,
    F32 = 1,
    F16 = 2,
}

public enum TranscribePncMode
{
    Default = 0,
    Off = 1,
    On = 2,
}

public enum TranscribeItnMode
{
    Default = 0,
    Off = 1,
    On = 2,
}

public enum TranscribeDiarizeMode
{
    Default = 0,
    Off = 1,
    On = 2,
}

public enum TranscribeTranscriptStyle
{
    Default = 0,
    Verbatim = 1,
    Clean = 2,
}

public enum TranscribeFeature
{
    InitialPrompt = 0,
    TemperatureFallback = 1,
    LongForm = 2,
    Cancellation = 3,
    Pnc = 4,
    Itn = 5,
    Diarization = 6,
    Vocabulary = 7,
    ContextPrompt = 8,
    Instruct = 9,
    TranscriptPrefix = 10,
    TranscriptStyle = 11,
}

[Flags]
public enum TranscribeRoles : uint
{
    None = 0,
    Asr = 1u << 0,
    Diarize = 1u << 1,
    LangId = 1u << 2,
    Vad = 1u << 3,
    Turn = 1u << 4,
}

public enum TranscribeStreamState
{
    Idle = 0,
    Active = 1,
    Finished = 2,
    Failed = 3,
}

public enum TranscribeStreamCommitPolicy
{
    Auto = 0,
    OnFinalize = 1,
    StablePrefix = 2,
}

public enum TranscribeExtensionSlot
{
    Run = 0,
    Stream = 1,
    DiarizeRun = 2,
}
