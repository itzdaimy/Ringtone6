using Ringtone6.Core;
using Ringtone6.Core.Audio;
using Ringtone6.Core.Game;
using Ringtone6.Core.Install;

var build = SupportedBuild.Current;
var workspace = Directory.CreateTempSubdirectory("ringtone6-checks-");
var failures = 0;

try
{
    Check("a short WAV fills the slot with exact stock-sized packets", () =>
    {
        var clip = RingtoneClip.Read(WriteTone(workspace, "short.wav", seconds: 3), build);
        Expect(!clip.Trimmed && Math.Abs(clip.AudioFrames - 3 * RingtoneFormat.SampleRate) < 64, "short clip length");
        var packets = OpusCodecs.EncodeRingtone(clip.Samples, build.PacketCount);
        Expect(packets.Count == build.PacketCount, "packet count");
        Expect(packets.All(packet => packet.Length == RingtoneFormat.PacketSize && packet[0] == RingtoneFormat.PacketHeader), "packet format");
        var decoder = OpusCodecs.CreateRingtoneDecoder();
        var output = new short[RingtoneFormat.FramesPerPacket * RingtoneFormat.Channels];
        var loudest = 0;
        foreach (var packet in packets.Take(100))
        {
            decoder.Decode(packet, output, RingtoneFormat.FramesPerPacket, false);
            loudest = Math.Max(loudest, output.Max(sample => Math.Abs((int)sample)));
        }

        Expect(loudest > 4000, "decoded tone is audible");
    });

    Check("a long WAV is trimmed to the stock length with a fade-out", () =>
    {
        var clip = RingtoneClip.Read(WriteTone(workspace, "long.wav", seconds: 25), build);
        Expect(clip.Trimmed && clip.AudioFrames == build.PlayableFrames, "trimmed length");
        var tail = clip.Samples.AsSpan((build.PlayableFrames - 10) * RingtoneFormat.Channels, 10 * RingtoneFormat.Channels);
        Expect(tail.ToArray().All(sample => Math.Abs((int)sample) < 100), "faded tail");
    });

    Check("a file that is not audio is rejected", () =>
    {
        var path = Path.Combine(workspace.FullName, "notes.mp3");
        File.WriteAllText(path, "this is not audio");
        ExpectThrows<RingtoneException>(() => RingtoneClip.Read(path, build));
        ExpectThrows<RingtoneException>(() => RingtoneClip.Read(Path.ChangeExtension(path, ".txt"), build));
    });

    var archive = Path.Combine(workspace.FullName, "archive.bin");
    var original = Enumerable.Range(0, 8192).Select(index => (byte)index).ToArray();
    var replacement = Enumerable.Repeat((byte)0xAB, 1024).ToArray();
    Func<byte[], bool> recognizesOriginal = bank => bank.AsSpan().SequenceEqual(original.AsSpan(2048, 1024));

    Check("a locked archive is left unchanged", () =>
    {
        File.WriteAllBytes(archive, original);
        using (new FileStream(archive, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            var error = ExpectThrows<RingtoneException>(() => ArchivePatcher.ReplaceBank(archive, 2048, replacement, recognizesOriginal));
            Expect(error.Message.StartsWith("Close the game"), "locked message");
        }

        Expect(File.ReadAllBytes(archive).SequenceEqual(original), "archive unchanged");
    });

    Check("an unrecognized bank is left unchanged", () =>
    {
        File.WriteAllBytes(archive, original);
        ExpectThrows<RingtoneException>(() => ArchivePatcher.ReplaceBank(archive, 2048, replacement, _ => false));
        Expect(File.ReadAllBytes(archive).SequenceEqual(original), "archive unchanged");
    });

    Check("a recognized bank is replaced in place", () =>
    {
        File.WriteAllBytes(archive, original);
        ArchivePatcher.ReplaceBank(archive, 2048, replacement, recognizesOriginal);
        var patched = File.ReadAllBytes(archive);
        Expect(patched.AsSpan(2048, 1024).SequenceEqual(replacement), "bank written");
        Expect(patched.AsSpan(0, 2048).SequenceEqual(original.AsSpan(0, 2048)) &&
            patched.AsSpan(3072).SequenceEqual(original.AsSpan(3072)), "surrounding bytes kept");
    });

    if (args.FirstOrDefault() is { } gameDirectory)
    {
        Check("the live stock bank accepts a replacement that only changes the ringtone", () =>
        {
            byte[] stockBank;
            using (var stream = File.OpenRead(Path.Combine(gameDirectory, LarpSetup.AudioArchiveName)))
            {
                stockBank = new byte[build.BankLength];
                stream.Position = build.BankOffset;
                stream.ReadExactly(stockBank);
            }

            Expect(RingtoneBank.IsStock(stockBank, build), "stock bank hash");
            var clip = RingtoneClip.Read(WriteTone(workspace, "game.wav", seconds: 5), build);
            var bank = RingtoneBank.CreateReplacement(stockBank, OpusCodecs.EncodeRingtone(clip.Samples, build.PacketCount), build);
            RingtoneBank.Validate(bank, stockBank, build);
            Expect(!bank.SequenceEqual(stockBank) && RingtoneBank.MatchesOutsideRingtone(bank, stockBank, build), "only ringtone changed");
            Expect(RingtoneBank.IsStock(stockBank, build), "stock bank untouched");
        });
    }
}
finally
{
    workspace.Delete(recursive: true);
}

Console.WriteLine(failures == 0 ? "All checks passed." : $"{failures} check(s) failed.");
return failures == 0 ? 0 : 1;

void Check(string name, Action check)
{
    try
    {
        check();
        Console.WriteLine($"PASS {name}");
    }
    catch (Exception error)
    {
        failures++;
        Console.WriteLine($"FAIL {name}: {error.Message}");
    }
}

static void Expect(bool condition, string what)
{
    if (!condition)
    {
        throw new InvalidOperationException($"expected {what}");
    }
}

static T ExpectThrows<T>(Action action) where T : Exception
{
    try
    {
        action();
    }
    catch (T error)
    {
        return error;
    }

    throw new InvalidOperationException($"expected {typeof(T).Name}");
}

static string WriteTone(DirectoryInfo directory, string name, int seconds)
{
    const int sampleRate = 44_100;
    var path = Path.Combine(directory.FullName, name);
    var frames = seconds * sampleRate;
    using var writer = new BinaryWriter(File.Create(path));
    writer.Write("RIFF"u8);
    writer.Write(36 + frames * 2);
    writer.Write("WAVEfmt "u8);
    writer.Write(16);
    writer.Write((short)1);
    writer.Write((short)1);
    writer.Write(sampleRate);
    writer.Write(sampleRate * 2);
    writer.Write((short)2);
    writer.Write((short)16);
    writer.Write("data"u8);
    writer.Write(frames * 2);
    for (var frame = 0; frame < frames; frame++)
    {
        writer.Write((short)(12000 * Math.Sin(2 * Math.PI * 880 * frame / sampleRate)));
    }

    return path;
}
