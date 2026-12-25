using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using TranscribeDotNet;

if (args.Length < 2)
{
    Console.Error.WriteLine("Usage: StreamingSample <model.gguf|model.bin> <audio.wav> [--artifact-dir <dir>] [--lang <code>]");
    return 2;
}

var modelPath = args[0];
var audioPath = args[1];
string? artifactDir = null;
string? language = null;

for (var i = 2; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--artifact-dir" when i + 1 < args.Length:
            artifactDir = args[++i];
            break;
        case "--lang" when i + 1 < args.Length:
            language = args[++i];
            break;
    }
}

if (artifactDir is not null)
    TranscribeRuntime.InitBackends(artifactDir);
else
    TranscribeRuntime.InitBackends();

using var model = Model.Load(modelPath);
Console.Error.WriteLine($"model: arch={model.Arch} variant={model.Variant} backend={model.BackendName}");

var pcm = ReadWav16kMono(audioPath);
using var session = model.CreateSession();

try
{
    using var stream = session.BeginStream(new RunOptions { Language = language });

const int chunkSamples = 16000; // 1 second
for (var offset = 0; offset < pcm.Length; offset += chunkSamples)
{
    var count = Math.Min(chunkSamples, pcm.Length - offset);
    var update = stream.Feed(pcm.AsSpan(offset, count));
    if (update.CommittedChanged || update.TentativeChanged)
    {
        var text = stream.GetText();
        Console.Error.WriteLine($"[rev={update.Revision}] committed=\"{text.CommittedText}\" tentative=\"{text.TentativeText}\"");
    }
}

    stream.FinalizeStream();
    var finalText = stream.GetText();
    Console.WriteLine(finalText.FullText);
    return 0;
}
catch (TranscribeException ex) when (ex.Status == TranscribeStatus.NotImplemented)
{
    Console.Error.WriteLine($"Streaming is not supported for this model/backend: {ex.Message}");
    Console.Error.WriteLine("Falling back to non-streaming run.");

    var result = session.Run(pcm, new RunOptions { Language = language });
    Console.WriteLine(result.Text);
    return 0;
}

static float[] ReadWav16kMono(string path)
{
    using var reader = new WaveFileReader(path);
    ISampleProvider samples = reader.ToSampleProvider();
    if (samples.WaveFormat.Channels == 2)
        samples = new StereoToMonoSampleProvider(samples) { LeftVolume = 0.5f, RightVolume = 0.5f };
    else if (samples.WaveFormat.Channels != 1)
        throw new NotSupportedException($"Unsupported channel count: {samples.WaveFormat.Channels}");

    if (samples.WaveFormat.SampleRate != 16000)
        samples = new WdlResamplingSampleProvider(samples, 16000);

    var buffer = new float[4096];
    var pcm = new List<float>();
    int read;
    while ((read = samples.Read(buffer.AsSpan())) > 0)
        pcm.AddRange(buffer.AsSpan(0, read));
    return pcm.ToArray();
}
