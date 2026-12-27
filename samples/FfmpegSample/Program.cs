// Transcribes any audio or video file that ffmpeg can decode and prints the text.
// ffmpeg must be on PATH.

using System.Diagnostics;
using System.Runtime.InteropServices;
using TranscribeDotNet;

if (args.Length < 2)
{
    Console.Error.WriteLine("Usage: FfmpegSample <model.gguf|model.bin> <audio or video file> [--lang <code>]");
    return 2;
}

var modelPath = args[0];
var inputPath = args[1];
string? language = null;

for (var i = 2; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--lang" when i + 1 < args.Length:
            language = args[++i];
            break;
        default:
            Console.Error.WriteLine($"Unknown or incomplete option: {args[i]}");
            return 2;
    }
}

if (!IsOnPath("ffmpeg"))
{
    Console.Error.WriteLine("ffmpeg is not on PATH. Install it from https://ffmpeg.org/download.html");
    return 1;
}

TranscribeRuntime.InitBackends();

using var model = Model.Load(modelPath);
Console.Error.WriteLine($"model: arch={model.Arch} variant={model.Variant} backend={model.BackendName}");

using var session = model.CreateSession();
var result = session.Run(await Read16KMonoAsync(inputPath), new RunOptions { Language = language });
Console.WriteLine(result.Text);
return 0;

static bool IsOnPath(string name)
{
    var file = OperatingSystem.IsWindows() ? name + ".exe" : name;
    return (Environment.GetEnvironmentVariable("PATH") ?? "")
        .Split(Path.PathSeparator)
        .Any(dir => File.Exists(Path.Combine(dir, file)));
}

// ffmpeg writes the audio track to stdout as 16 kHz mono f32le PCM, whatever the container or codec.
// transcribe.cpp takes that PCM in [-1, 1].
static async Task<float[]> Read16KMonoAsync(string path)
{
    var start = new ProcessStartInfo("ffmpeg")
    {
        UseShellExecute = false,
        RedirectStandardOutput = true,
        RedirectStandardError = true
    };
    foreach (var arg in new[]
                 { "-nostdin", "-v", "error", "-i", path, "-ar", "16000", "-ac", "1", "-f", "f32le", "pipe:1" })
        start.ArgumentList.Add(arg);

    using var ffmpeg = Process.Start(start) ?? throw new InvalidOperationException("ffmpeg did not start.");
    // Read stderr while stdout is still streaming, or a full stderr pipe blocks ffmpeg.
    var errors = ffmpeg.StandardError.ReadToEndAsync();
    using var raw = new MemoryStream();
    await ffmpeg.StandardOutput.BaseStream.CopyToAsync(raw);
    await ffmpeg.WaitForExitAsync();

    if (ffmpeg.ExitCode != 0)
        throw new InvalidOperationException($"ffmpeg exited with code {ffmpeg.ExitCode}: {await errors}");
    return MemoryMarshal.Cast<byte, float>(raw.GetBuffer().AsSpan(0, checked((int)raw.Length))).ToArray();
}