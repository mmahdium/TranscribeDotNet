using TranscribeDotNet.Native;

namespace TranscribeDotNet.Tests;

public class ContractTests
{
    [Theory]
    [InlineData("0.6.0", "0.6.0")]
    [InlineData("0.6.0.post3", "0.6.0")]
    [InlineData("0.6.0-dev", "0.6.0")]
    [InlineData(" 1.2.3+abc ", "1.2.3")]
    public void NormalizeVersion_StripsSuffix(string input, string expected)
    {
        Assert.Equal(expected, NativeContract.NormalizeVersion(input));
    }

    [Fact]
    public void ValidateContractFile_AcceptsMatchingContract()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, """{"version":"0.6.0","header_hash":"bbf5386cbd965136","backends":["cpu"]}""");
            NativeContract.ValidateContractFile(path);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void ValidateContractFile_RejectsVersionMismatch()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, """{"version":"0.5.0","header_hash":"bbf5386cbd965136"}""");
            var ex = Assert.Throws<DllNotFoundException>(() => NativeContract.ValidateContractFile(path));
            Assert.Contains("version mismatch", ex.Message);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void ValidateContractFile_RejectsHashMismatch()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, """{"version":"0.6.0","header_hash":"deadbeef"}""");
            var ex = Assert.Throws<DllNotFoundException>(() => NativeContract.ValidateContractFile(path));
            Assert.Contains("header_hash mismatch", ex.Message);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void ValidateContractFile_RejectsMissingVersion()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, """{"header_hash":"bbf5386cbd965136"}""");
            var ex = Assert.Throws<DllNotFoundException>(() => NativeContract.ValidateContractFile(path));
            Assert.Contains("missing required 'version'", ex.Message);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void ValidateContractFile_RejectsMissingHeaderHash()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, """{"version":"0.6.0"}""");
            var ex = Assert.Throws<DllNotFoundException>(() => NativeContract.ValidateContractFile(path));
            Assert.Contains("missing required 'header_hash'", ex.Message);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void ValidateContractFile_RejectsMalformedJson()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, "{not json");
            var ex = Assert.Throws<DllNotFoundException>(() => NativeContract.ValidateContractFile(path));
            Assert.Contains("not valid JSON", ex.Message);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void ValidateArtifactDir_MissingContract_IsNoOp()
    {
        var dir = Path.Combine(Path.GetTempPath(), "tdn-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try { NativeContract.ValidateArtifactDir(dir); }
        finally { Directory.Delete(dir); }
    }

    [Fact]
    public void ValidateLibraryPath_NoContract_IsNoOp()
    {
        NativeContract.ValidateLibraryPath(Path.Combine(Path.GetTempPath(), "tdn-" + Guid.NewGuid().ToString("N"), "libtranscribe.so"));
    }
}
