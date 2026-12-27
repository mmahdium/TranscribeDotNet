# ffmpeg sample

`samples/FfmpegSample` transcribes any audio or video file that the host ffmpeg can decode, and it has no package of its own. It shows how to turn any input into the PCM the library takes.

## How it decodes

1. It looks for `ffmpeg` on `PATH` before loading the model. Without it the sample prints a message and exits with code 1.
2. It starts ffmpeg with this argument list. Each argument goes through `ProcessStartInfo.ArgumentList`, so a file name with spaces or quotes needs no quoting.

   ```
   ffmpeg -nostdin -v error -i <file> -ar 16000 -ac 1 -f f32le pipe:1
   ```

3. It reads stdout into memory and stderr at the same time, waits for ffmpeg to exit, and on a non-zero exit code throws `InvalidOperationException` with the ffmpeg error text.
4. It reads the bytes as `float` values through `MemoryMarshal.Cast` and copies them into a `float[]` for `Session.Run`.

`-ar 16000 -ac 1 -f f32le` is the whole conversion. ffmpeg resamples, mixes every channel down to one, and writes raw little-endian float32 samples, which is what transcribe.cpp takes in [-1, 1]. For a video file it reads the audio track and drops the rest.

## Why it is built this way

- The PCM goes through a pipe and not through a temp file. There is no file to delete and no temp directory that has to be writable.
- stdout is read through `BaseStream`. The text API of `StreamReader` would decode the bytes as text and corrupt them.
- stderr is drained on another task while stdout streams. A full stderr pipe would block ffmpeg, and the sample would wait forever.
- The PATH check runs before the model load, so a missing ffmpeg fails at once instead of after the model is in memory.

## Compared with TranscribeCppSharp

`TranscribeCppSharp` decodes through ffmpeg in its `AudioLoader` as well. Three differences are deliberate.

- It writes the PCM to a private temp file and removes it afterwards. The sample pipes.
- It takes ffmpeg from `TRANSCRIBE_FFMPEG` or from PATH entries that no other user can write to. The sample uses the first `ffmpeg` on PATH, because the path comes from the person running it.
- It passes `-protocol_whitelist file`. The sample does not restrict protocols.

## Checked

On 2026-12-27, published as a Native AOT binary and run with ffmpeg n9.1, the Vulkan bundle and whisper-large-v3-turbo:

- A 12 s MP3 and a 12 s MP4 with an H.264 video track, both cut from the test WAV at 30 s, gave identical 41-word text.
- The full 124.6 s 48 kHz stereo WAV gave 411 words.
- With no ffmpeg on PATH the sample exited with 1 and a message, before the model loaded.
- A missing file and a video-only MP4 ended in an exception that carries the ffmpeg stderr.

## Open

- ffmpeg picks its default audio stream. The sample has no option to choose another track. MKV and WebM input were not tried.
- The whole PCM sits in memory twice for the copy, once as bytes and once as floats.
- The code assumes a little-endian host.
- Runs on the full WAV sometimes crash at process exit after the transcript is printed. The cause is in the NVIDIA driver. See [Open issues](open-issues.md).
