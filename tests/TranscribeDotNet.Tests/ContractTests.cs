using System.Runtime.InteropServices;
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
        try
        {
            NativeContract.ValidateArtifactDir(dir);
        }
        finally
        {
            Directory.Delete(dir);
        }
    }

    [Fact]
    public void ValidateLibraryPath_NoContract_IsNoOp()
    {
        NativeContract.ValidateLibraryPath(Path.Combine(Path.GetTempPath(), "tdn-" + Guid.NewGuid().ToString("N"),
            "libtranscribe.so"));
    }

    [Fact]
    public unsafe void AbortCallback_ReturnsOneOnlyForACancelledToken()
    {
        delegate* unmanaged[Cdecl]<void*, byte> callback = &Interop.AbortCallback;
        using var pending = new CancellationTokenSource();
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        var pendingHandle = GCHandle.Alloc(pending.Token);
        var cancelledHandle = GCHandle.Alloc(cancelled.Token);
        try
        {
            Assert.Equal(0, callback(null));
            Assert.Equal(0, callback((void*)GCHandle.ToIntPtr(pendingHandle)));
            Assert.Equal(1, callback((void*)GCHandle.ToIntPtr(cancelledHandle)));
        }
        finally
        {
            pendingHandle.Free();
            cancelledHandle.Free();
        }
    }

    [Fact]
    public unsafe void NativeStrings_RoundTripsUtf8()
    {
        using var strings = new NativeStrings();
        const string text = "héllo → 世界";
        Assert.Equal(text, Interop.PtrToStringUtf8(strings.AddString(text)));
        Assert.True(strings.AddString(null) is null);

        var array = strings.AddStringArray(["a", "ü"], out var count);
        Assert.Equal(2, count);
        Assert.Equal("a", Interop.PtrToStringUtf8(array[0]));
        Assert.Equal("ü", Interop.PtrToStringUtf8(array[1]));
        Assert.True(strings.AddStringArray([], out count) is null);
        Assert.Equal(0, count);
        Assert.True(strings.AddStringArray(null, out count) is null);
        Assert.Throws<ArgumentException>(() => strings.AddStringArray(["a", null!], out _));
    }

    [Fact]
    public unsafe void Interop_Strings_RoundTripUtf8()
    {
        const string text = "héllo → 世界";
        var ptr = Interop.StringToUtf8(text);
        try
        {
            Assert.Equal(text, Interop.PtrToStringUtf8((sbyte*)ptr));
            Assert.Equal(text, Interop.PtrToNullableStringUtf8((sbyte*)ptr));
        }
        finally
        {
            Interop.FreeUtf8(ptr);
        }

        Assert.Equal(string.Empty, Interop.PtrToStringUtf8(null));
        Assert.Null(Interop.PtrToNullableStringUtf8(null));
    }
}