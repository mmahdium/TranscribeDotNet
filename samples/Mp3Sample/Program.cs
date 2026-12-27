// Transcribes an MP3 file with a fully managed decoder and prints the text.
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using NLayer.NAudioSupport;
using TranscribeDotNet;

if (args.Length < 2)
{
    Console.Error.WriteLine("Usage: Mp3Sample <model.gguf|model.bin> <audio.mp3> [--lang <code>]");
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

// NLayer decodes MP3 in managed code, so this sample needs no system library beyond transcribe.cpp's.
// transcribe.cpp takes 16 kHz mono float32 PCM in [-1, 1].
static float[] Read16kMono(string path)
{
    using var mp3 = new Mp3FileReaderBase(path, format => new Mp3FrameDecompressor(format));
    ISampleProvider samples = mp3.ToSampleProvider();
    if (samples.WaveFormat.Channels == 2)
        samples = new StereoToMonoSampleProvider(samples) { LeftVolume = 0.5f, RightVolume = 0.5f };

    if (samples.WaveFormat.SampleRate != 16000)
        samples = new WdlResamplingSampleProvider(samples, 16000);

    var buffer = new float[4096];
    var pcm = new List<float>();
    int read;
    while ((read = samples.Read(buffer.AsSpan())) > 0)
        pcm.AddRange(buffer.AsSpan(0, read));
    return pcm.ToArray();
}
