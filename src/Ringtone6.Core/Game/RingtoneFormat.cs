namespace Ringtone6.Core.Game;

public static class RingtoneFormat
{
    public const int SampleRate = 48_000;
    public const int Channels = 2;
    public const int FramesPerPacket = 960;
    public const int PacketSize = 320;
    public const int Bitrate = PacketSize * 8 * SampleRate / FramesPerPacket;
    public const byte PacketHeader = 0xFC;
}
