namespace TranscribeDotNet.Tests;

public class OptionsAndErrorTests
{
    [Fact]
    public void ModelOptions_Defaults_AreStable()
    {
        var o = new ModelOptions();
        Assert.Equal(TranscribeBackend.Auto, o.Backend);
        Assert.Null(o.DeviceIndex);
        Assert.False(o.NoMmap);
        Assert.False(o.MetadataOnly);
    }

    [Fact]
    public void RunOptions_Defaults_AreStable()
    {
        var o = new RunOptions();
        Assert.Equal(TranscribeTask.Transcribe, o.Task);
        Assert.Equal(TranscribeTimestampKind.Auto, o.Timestamps);
        Assert.Equal(TranscribePncMode.Default, o.Pnc);
        Assert.Equal(TranscribeItnMode.Default, o.Itn);
        Assert.Equal(TranscribeDiarizeMode.Default, o.Diarize);
        Assert.Equal(TranscribeTranscriptStyle.Default, o.TranscriptStyle);
        Assert.Null(o.Language);
        Assert.Null(o.TargetLanguage);
        Assert.False(o.KeepSpecialTags);
        Assert.Equal(-1, o.SpeculativeDrafts);
        Assert.Null(o.Vocabulary);
        Assert.Equal(default, o.CancellationToken);
    }

    [Fact]
    public void Model_Load_RejectsNegativeDeviceIndex()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            Model.Load("model.gguf", new ModelOptions { DeviceIndex = -1 }));
        Assert.Contains("DeviceIndex", ex.Message);
    }

    [Fact]
    public void VadOptions_Defaults_MatchNativeContract()
    {
        var o = new VadOptions();
        Assert.Equal(0.5, o.Threshold);
        Assert.Equal(-1, o.NegThreshold);
        Assert.Equal(250, o.MinSpeechMs);
        Assert.Equal(100, o.MinSilenceMs);
        Assert.Equal(30, o.SpeechPadMs);
        Assert.Equal(0, o.MaxSpeechMs);
    }

    [Fact]
    public void TurnOptions_Default_UsesModelThreshold()
    {
        var o = new TurnOptions();
        Assert.Equal(-1, o.Threshold);
    }

    [Fact]
    public void AbortedException_CarriesPartialTranscript()
    {
        var partial = MakeTranscript("partial");
        var ex = new TranscribeAbortedException("aborted", partial);

        Assert.Equal(TranscribeStatus.Aborted, ex.Status);
        Assert.Same(partial, ex.Partial);
        Assert.Contains("aborted", ex.Message);
    }

    [Fact]
    public void OutputException_CarriesPartialAndStatus()
    {
        var partial = MakeTranscript("cut");
        var ex = new TranscribeOutputException(TranscribeStatus.OutputTruncated, "truncated", partial);

        Assert.Equal(TranscribeStatus.OutputTruncated, ex.Status);
        Assert.Same(partial, ex.Partial);
    }

    [Fact]
    public void BatchResult_ReportsSuccessOnlyForOk()
    {
        var ok = new BatchResult(0, TranscribeStatus.Ok, MakeTranscript("ok"), null);
        var bad = new BatchResult(1, TranscribeStatus.InvalidArgument, null, new TranscribeException(TranscribeStatus.InvalidArgument, "bad"));

        Assert.True(ok.IsSuccess);
        Assert.False(bad.IsSuccess);
    }

    private static Transcript MakeTranscript(string text) => new()
    {
        Text = text,
        RawText = text,
        DetectedLanguage = "en",
        TimestampKind = TranscribeTimestampKind.Segment,
        Segments = [],
        Words = [],
        Tokens = [],
        SpeakerSegments = [],
        Timings = new TranscribeTimings(0, 0, 0, 0),
    };
}
