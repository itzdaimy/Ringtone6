using System.Runtime.InteropServices;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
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
            using var reader = OpenReader(path);
            var source = ToRingtoneFormat(reader.ToSampleProvider());
            var playableSamples = build.PlayableFrames * RingtoneFormat.Channels;
            var buffer = new float[RingtoneFormat.SampleRate * RingtoneFormat.Channels / 10];
            var filled = 0;
            while (filled < playableSamples)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var read = source.Read(buffer.AsSpan(0, Math.Min(buffer.Length, playableSamples - filled)));
                if (read == 0)
                {
                    break;
                }

                for (var index = 0; index < read; index++)
                {
                    samples[filled + index] = ToPcm16(buffer[index]);
                }

                filled += read;
            }

            audioFrames = filled / RingtoneFormat.Channels;
            trimmed = filled == playableSamples && source.Read(buffer) > 0;
        }
        catch (Exception error) when (error is COMException or InvalidDataException or ArgumentException or InvalidOperationException
            or IOException or FormatException or NotSupportedException)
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

    private static WaveStream OpenReader(string path)
    {
        if (Path.GetExtension(path).Equals(".wav", StringComparison.OrdinalIgnoreCase))
        {
            var wave = new WaveFileReader(path);
            if (wave.WaveFormat.Encoding is WaveFormatEncoding.Pcm or WaveFormatEncoding.IeeeFloat or WaveFormatEncoding.Extensible)
            {
                return wave;
            }

            wave.Dispose();
        }

        return new MediaFoundationReader(path);
    }

    private static ISampleProvider ToRingtoneFormat(ISampleProvider source)
    {
        var stereo = source.WaveFormat.Channels switch
        {
            1 => new MonoToStereoSampleProvider(source),
            2 => source,
            _ => FrontChannels(source),
        };
        return stereo.WaveFormat.SampleRate == RingtoneFormat.SampleRate
            ? stereo
            : new WdlResamplingSampleProvider(stereo, RingtoneFormat.SampleRate);
    }

    private static MultiplexingSampleProvider FrontChannels(ISampleProvider source)
    {
        var front = new MultiplexingSampleProvider([source], RingtoneFormat.Channels);
        front.ConnectInputToOutput(0, 0);
        front.ConnectInputToOutput(1, 1);
        return front;
    }

    private static short ToPcm16(float sample) =>
        (short)Math.Clamp(Math.Round(sample * short.MaxValue), short.MinValue, short.MaxValue);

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
