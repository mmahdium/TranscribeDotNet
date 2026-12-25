namespace TranscribeDotNet;

/// <summary>Status codes returned by the transcribe.cpp C ABI.</summary>
public enum TranscribeStatus
{
    Ok = 0,
    InvalidArgument = 1,
    NotImplemented = 2,
    FileNotFound = 3,
    Gguf = 4,
    UnsupportedArch = 5,
    UnsupportedVariant = 6,
    OutOfMemory = 7,
    Backend = 8,
    SampleRate = 9,
    UnsupportedLanguage = 10,
    UnsupportedTask = 11,
    UnsupportedTimestamps = 12,
    Aborted = 13,
    BadStructSize = 14,
    UnsupportedPnc = 15,
    UnsupportedItn = 16,
    InputTooLong = 17,
    OutputTruncated = 18,
    OutputRepetition = 19,
    UnsupportedRole = 20,
    InputTooShort = 21,
}
