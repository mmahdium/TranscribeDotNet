namespace TranscribeDotNet;

/// <summary>Error from the native transcribe.cpp library.</summary>
public class TranscribeException : Exception
{
    public TranscribeException(TranscribeStatus status, string message)
        : base(message)
    {
        Status = status;
    }

    /// <summary>Native status code.</summary>
    public TranscribeStatus Status { get; }
}

/// <summary>Run was aborted by a cancellation callback. Partial transcript may be available.</summary>
public sealed class TranscribeAbortedException : TranscribeException
{
    public TranscribeAbortedException(string message, Transcript? partial = null)
        : base(TranscribeStatus.Aborted, message)
    {
        Partial = partial;
    }

    /// <summary>Partial transcript produced before abort, when available.</summary>
    public Transcript? Partial { get; }
}

/// <summary>Decode stopped before end-of-stream because the output hit a limit or repetition guard.</summary>
public sealed class TranscribeOutputException : TranscribeException
{
    public TranscribeOutputException(TranscribeStatus status, string message, Transcript? partial = null)
        : base(status, message)
    {
        Partial = partial;
    }

    /// <summary>Partial transcript produced before truncation/repetition stop, when available.</summary>
    public Transcript? Partial { get; }
}

/// <summary>The operation is invalid because another compute/stream is active on the same model.</summary>
public sealed class TranscribeBusyException : TranscribeException
{
    public TranscribeBusyException(string message)
        : base(TranscribeStatus.InvalidArgument, message)
    {
    }
}
