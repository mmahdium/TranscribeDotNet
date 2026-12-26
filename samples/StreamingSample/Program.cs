// Streams a WAV file into a transcription stream one second at a time and prints the text as it commits.
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using TranscribeDotNet;

if (args.Length < 2)
{
    Console.Error.WriteLine("Usage: StreamingSample <model.gguf|model.bin> <audio.wav> [--lang <code>]");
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

try
{
    using var stream = session.BeginStream(new RunOptions { Language = language });

    foreach (var chunk in ReadChunks16kMono(audioPath))
    {
        var update = stream.Feed(chunk);
        if (update.CommittedChanged || update.TentativeChanged)
        {
            // GetText() returns owned strings; the GetTranscript() rows only stay valid until the next Feed.
            var text = stream.GetText();
            Console.Error.WriteLine($"[rev={update.Revision}] committed=\"{text.CommittedText}\" tentative=\"{text.TentativeText}\"");
        }
    }

    stream.FinalizeStream();
    Console.WriteLine(stream.GetText().FullText);
    return 0;
}
catch (TranscribeException ex) when (ex.Status == TranscribeStatus.NotImplemented)
{
    // Not all models support streaming: run the whole file instead.
    Console.Error.WriteLine($"Streaming not supported: {ex.Message}");
    var pcm = ReadChunks16kMono(audioPath).SelectMany(chunk => chunk).ToArray();
    Console.WriteLine(session.Run(pcm, new RunOptions { Language = language }).Text);
    return 0;
}

// Decodes a WAV file as 16 kHz mono float32 PCM in [-1, 1], one second per chunk.
static IEnumerable<float[]> ReadChunks16kMono(string path)
{
    using var reader = new WaveFileReader(path);
    ISampleProvider samples = reader.ToSampleProvider();
    if (samples.WaveFormat.Channels == 2)
        samples = new StereoToMonoSampleProvider(samples) { LeftVolume = 0.5f, RightVolume = 0.5f };
    else if (samples.WaveFormat.Channels != 1)
        throw new NotSupportedException($"Unsupported channel count: {samples.WaveFormat.Channels}");

    if (samples.WaveFormat.SampleRate != 16000)
        samples = new WdlResamplingSampleProvider(samples, 16000);

    var buffer = new float[16000];
    int read;
    while ((read = samples.Read(buffer.AsSpan())) > 0)
        yield return buffer[..read];
}
