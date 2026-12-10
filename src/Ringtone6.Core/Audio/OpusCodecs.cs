using Concentus;
using Concentus.Enums;
using Ringtone6.Core.Game;

namespace Ringtone6.Core.Audio;

public static class OpusCodecs
{
    public static IOpusEncoder CreateRingtoneEncoder()
    {
        OpusCodecFactory.AttemptToUseNativeLibrary = false;
        var encoder = OpusCodecFactory.CreateEncoder(RingtoneFormat.SampleRate, RingtoneFormat.Channels, OpusApplication.OPUS_APPLICATION_AUDIO);
        encoder.Bitrate = RingtoneFormat.Bitrate;
        encoder.UseVBR = false;
        encoder.ForceMode = OpusMode.MODE_CELT_ONLY;
        encoder.Bandwidth = OpusBandwidth.OPUS_BANDWIDTH_FULLBAND;
        encoder.Complexity = 10;
        return encoder;
    }

    public static IOpusDecoder CreateRingtoneDecoder()
    {
        OpusCodecFactory.AttemptToUseNativeLibrary = false;
        return OpusCodecFactory.CreateDecoder(RingtoneFormat.SampleRate, RingtoneFormat.Channels);
    }

    public static IReadOnlyList<byte[]> EncodeRingtone(ReadOnlySpan<short> samples, int packetCount)
    {
        var samplesPerPacket = RingtoneFormat.FramesPerPacket * RingtoneFormat.Channels;
        if (samples.Length != packetCount * samplesPerPacket)
        {
            throw new ArgumentException("The audio does not match the ringtone length.", nameof(samples));
        }

        var encoder = CreateRingtoneEncoder();
        var packets = new byte[packetCount][];
        for (var index = 0; index < packetCount; index++)
        {
            var packet = new byte[RingtoneFormat.PacketSize];
            var written = encoder.Encode(samples.Slice(index * samplesPerPacket, samplesPerPacket), RingtoneFormat.FramesPerPacket, packet, packet.Length);
            if (written != RingtoneFormat.PacketSize || packet[0] != RingtoneFormat.PacketHeader)
            {
                throw new InvalidDataException("The encoder produced a packet that does not match the stock ringtone format.");
            }

            packets[index] = packet;
        }

        return packets;
    }
}
