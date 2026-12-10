using System.Runtime.InteropServices;
using NAudio.Wave;
using Ringtone6.Core.Game;

namespace Ringtone6.Core.Audio;

public sealed record RingtoneClip(short[] Samples, int AudioFrames, bool Trimmed)
{
    private const double FadeOutSeconds = 0.5;

    public static IReadOnlyList<string> SupportedExtensions { get; } = [".wav", ".mp3"];

    public static bool IsSupportedFile(string path) =>
        SupportedExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);

    public static RingtoneClip Read(string path, SupportedBuild build, CancellationToken cancellationToken = default)
    {
        var name = Path.GetFileName(path);
        if (!IsSupportedFile(path))
        {
            throw new RingtoneException($"{name} is not a WAV or MP3 file.");
        }

        if (!File.Exists(path))
        {
            throw new RingtoneException($"{name} no longer exists.");
        }

        var totalFrames = build.PacketCount * RingtoneFormat.FramesPerPacket;
        var samples = new short[totalFrames * RingtoneFormat.Channels];
        int audioFrames;
        bool trimmed;
        try
        {
            using var reader = new MediaFoundationReader(path);
            using var resampler = new MediaFoundationResampler(reader, new WaveFormat(RingtoneFormat.SampleRate, 16, RingtoneFormat.Channels))
            {
                ResamplerQuality = 60,
            };
            var playable = MemoryMarshal.AsBytes(samples.AsSpan(0, build.PlayableFrames * RingtoneFormat.Channels));
            var filled = 0;
            while (filled < playable.Length)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var read = resampler.Read(playable[filled..]);
                if (read == 0)
                {
                    break;
                }

                filled += read;
            }

            audioFrames = filled / (2 * RingtoneFormat.Channels);
            trimmed = audioFrames == build.PlayableFrames && resampler.Read(new byte[4096]) > 0;
        }
        catch (Exception error) when (error is COMException or InvalidDataException or ArgumentException or InvalidOperationException or IOException)
        {
            throw new RingtoneException($"{name} could not be read as audio. Choose a working WAV or MP3 file.", error);
        }

        if (audioFrames == 0 || samples.AsSpan(0, audioFrames * RingtoneFormat.Channels).IndexOfAnyExcept((short)0) < 0)
        {
            throw new RingtoneException($"{name} contains no audible sound.");
        }

        if (trimmed)
        {
            FadeOut(samples, audioFrames);
        }

        return new RingtoneClip(samples, audioFrames, trimmed);
    }

    private static void FadeOut(short[] samples, int endFrame)
    {
        var fadeFrames = Math.Min(endFrame, (int)(FadeOutSeconds * RingtoneFormat.SampleRate));
        var firstFrame = endFrame - fadeFrames;
        for (var frame = firstFrame; frame < endFrame; frame++)
        {
            var gain = (endFrame - frame) / (double)fadeFrames;
            for (var channel = 0; channel < RingtoneFormat.Channels; channel++)
            {
                var index = frame * RingtoneFormat.Channels + channel;
                samples[index] = (short)Math.Round(samples[index] * gain);
            }
        }
    }
}
