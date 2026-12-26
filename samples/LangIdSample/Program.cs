// Language identification example: score audio against model language labels.
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using TranscribeDotNet;

if (args.Length < 2)
{
    Console.Error.WriteLine("Usage: LangIdSample <langid-model.gguf> <audio.wav> [--artifact-dir <dir>] [--allowed en,fa,de]");
    return 2;
}

var modelPath = args[0];
var audioPath = args[1];
string? artifactDir = null;
string[]? allowed = null;

for (var i = 2; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--artifact-dir" when i + 1 < args.Length:
            artifactDir = args[++i];
            break;
        case "--allowed" when i + 1 < args.Length:
            allowed = args[++i].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            break;
    }
}

if (artifactDir is not null)
    TranscribeRuntime.InitBackends(artifactDir);
else
    TranscribeRuntime.InitBackends();

using var model = Model.Load(modelPath);
Console.Error.WriteLine($"model: arch={model.Arch} variant={model.Variant} roles={model.Roles}");

using var session = model.CreateLangIdSession();
var info = session.GetInfo();
Console.Error.WriteLine($"labels={info.LabelCount} sampleRate={info.SampleRate} minMs={info.MinAudioMs} maxMs={info.MaxAudioMs}");

var pcm = ReadWav16kMono(audioPath);
var result = session.Run(pcm, allowed: allowed);

Console.WriteLine($"allowed_mass={result.AllowedMass:F4}");
foreach (var c in result.Candidates.Take(10))
    Console.WriteLine($"{c.Code}\t{c.Probability:F4}\t{c.Name}");
return 0;

// transcribe.cpp expects 16 kHz mono float32 PCM in [-1, 1].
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
