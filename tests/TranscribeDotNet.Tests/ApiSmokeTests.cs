namespace TranscribeDotNet.Tests;

public class ApiSmokeTests
{
    [Fact]
    public void StatusEnum_MatchesNativeValues()
    {
        Assert.Equal(0, (int)TranscribeStatus.Ok);
        Assert.Equal(13, (int)TranscribeStatus.Aborted);
        Assert.Equal(20, (int)TranscribeStatus.UnsupportedRole);
        Assert.Equal(21, (int)TranscribeStatus.InputTooShort);
    }

    [Fact]
    public void Roles_AreFlags()
    {
        const TranscribeRoles roles = TranscribeRoles.Asr | TranscribeRoles.LangId;
        Assert.True(roles.HasFlag(TranscribeRoles.Asr));
        Assert.True(roles.HasFlag(TranscribeRoles.LangId));
        Assert.False(roles.HasFlag(TranscribeRoles.Vad));
    }
}