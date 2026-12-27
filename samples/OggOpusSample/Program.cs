// Transcribes an Ogg Vorbis or Opus file and prints the text.
using NAudio.SoundFile;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using TranscribeDotNet;

if (args.Length < 2)
{
    Console.Error.WriteLine("Usage: OggOpusSample <model.gguf|model.bin> <audio.ogg|audio.opus> [--lang <code>]");
    return 2;
}

var modelPath = args[0];
var audioPath = args[1];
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

TranscribeRuntime.InitBackends();

using var model = Model.Load(modelPath);
Console.Error.WriteLine($"model: arch={model.Arch} variant={model.Variant} backend={model.BackendName}");

using var session = model.CreateSession();
var result = session.Run(Read16kMono(audioPath), new RunOptions { Language = language });
Console.WriteLine(result.Text);
return 0;

// SoundFileReader decodes through the system libsndfile, which must be built with libvorbis and libopus.
// It yields float samples; transcribe.cpp takes 16 kHz mono float32 PCM in [-1, 1].
static float[] Read16kMono(string path)
{
    using var reader = new SoundFileReader(path);
    ISampleProvider samples = reader;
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
