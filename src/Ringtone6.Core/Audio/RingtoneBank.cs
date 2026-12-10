using System.Buffers.Binary;
using System.Security.Cryptography;
using Ringtone6.Core.Game;

namespace Ringtone6.Core.Audio;

public static class RingtoneBank
{
    private const int DataStart = 128;
    private const int BlockSizeOffset = 86;
    private const int ChannelCountOffset = 90;
    private const int ChannelInfoOffset = 94;
    private const int ChannelInfoSize = 16;
    private const int BlockChannelHeaderSize = 24;
    private const int BlockTableHeaderSize = 48;
    private const int PageSize = 2048;
    private const int PacketsPerPage = 6;

    public static bool IsStock(ReadOnlySpan<byte> bank, SupportedBuild build) =>
        bank.Length == build.BankLength &&
        Convert.ToHexString(SHA256.HashData(bank)).Equals(build.StockBankSha256, StringComparison.OrdinalIgnoreCase);

    public static IReadOnlyList<int> FindRingtonePackets(ReadOnlySpan<byte> bank, SupportedBuild build)
    {
        if (bank.Length != build.BankLength || !bank.StartsWith("ADAT"u8))
        {
            throw new InvalidDataException("The sound bank has an unexpected layout.");
        }

        var channelCount = ReadUInt32(bank, ChannelCountOffset);
        var siblingId = ReadUInt32(bank, ChannelInfoOffset);
        var ringtoneId = ReadUInt32(bank, ChannelInfoOffset + ChannelInfoSize);
        if (channelCount != 2 || siblingId != build.SiblingStreamId || ringtoneId != build.RingtoneStreamId)
        {
            throw new InvalidDataException("The sound bank does not contain the default ringtone stream.");
        }

        var blockSize = (int)ReadUInt32(bank, BlockSizeOffset);
        if (blockSize < PageSize || blockSize > bank.Length)
        {
            throw new InvalidDataException("The sound bank has an unexpected block size.");
        }

        var packets = new List<int>(build.PacketCount);
        for (var blockStart = DataStart; blockStart < bank.Length; blockStart += blockSize)
        {
            var blockEnd = Math.Min(bank.Length, blockStart + blockSize);
            var siblingPages = (int)ReadUInt32(bank, blockStart + 4);
            var ringtonePages = (int)ReadUInt32(bank, blockStart + BlockChannelHeaderSize + 4);
            var tableSize = BlockTableHeaderSize + 4 * (siblingPages + ringtonePages);
            var firstPage = blockStart + (tableSize + PageSize - 1) / PageSize * PageSize;
            for (var page = siblingPages; page < siblingPages + ringtonePages; page++)
            {
                var position = firstPage + page * PageSize;
                if (position + PageSize > blockEnd)
                {
                    throw new InvalidDataException("A ringtone page lies outside its sound bank block.");
                }

                for (var packet = 0; packet < PacketsPerPage; packet++)
                {
                    if (ReadUInt16(bank, position) != RingtoneFormat.PacketSize)
                    {
                        throw new InvalidDataException("A ringtone packet has an unexpected size.");
                    }

                    packets.Add(position + 2);
                    position += 2 + RingtoneFormat.PacketSize;
                }

                if (ReadUInt16(bank, position) != 0)
                {
                    throw new InvalidDataException("A ringtone page has an unexpected packet count.");
                }
            }
        }

        if (packets.Count != build.PacketCount)
        {
            throw new InvalidDataException("The ringtone stream has an unexpected packet count.");
        }

        return packets;
    }

    public static byte[] CreateReplacement(ReadOnlySpan<byte> stockBank, IReadOnlyList<byte[]> packets, SupportedBuild build)
    {
        var offsets = FindRingtonePackets(stockBank, build);
        if (packets.Count != offsets.Count)
        {
            throw new ArgumentException("The encoded ringtone does not fill the stock packet slots.", nameof(packets));
        }

        var replacement = stockBank.ToArray();
        for (var index = 0; index < offsets.Count; index++)
        {
            if (packets[index].Length != RingtoneFormat.PacketSize)
            {
                throw new ArgumentException("An encoded packet does not fit its stock slot.", nameof(packets));
            }

            packets[index].CopyTo(replacement, offsets[index]);
        }

        return replacement;
    }

    public static bool MatchesOutsideRingtone(ReadOnlySpan<byte> candidate, ReadOnlySpan<byte> stockBank, SupportedBuild build)
    {
        if (candidate.Length != stockBank.Length)
        {
            return false;
        }

        var position = 0;
        foreach (var offset in FindRingtonePackets(stockBank, build))
        {
            if (!candidate[position..offset].SequenceEqual(stockBank[position..offset]) ||
                candidate[offset] != RingtoneFormat.PacketHeader)
            {
                return false;
            }

            position = offset + RingtoneFormat.PacketSize;
        }

        return candidate[position..].SequenceEqual(stockBank[position..]);
    }

    public static void Validate(ReadOnlySpan<byte> replacement, ReadOnlySpan<byte> stockBank, SupportedBuild build)
    {
        if (!MatchesOutsideRingtone(replacement, stockBank, build))
        {
            throw new InvalidDataException("The new sound bank changes data outside the ringtone stream.");
        }

        var decoder = OpusCodecs.CreateRingtoneDecoder();
        var output = new short[RingtoneFormat.FramesPerPacket * RingtoneFormat.Channels];
        foreach (var offset in FindRingtonePackets(replacement, build))
        {
            var packet = replacement.Slice(offset, RingtoneFormat.PacketSize);
            if (decoder.Decode(packet, output, RingtoneFormat.FramesPerPacket, false) != RingtoneFormat.FramesPerPacket)
            {
                throw new InvalidDataException("A ringtone packet does not decode to a full frame.");
            }
        }
    }

    private static uint ReadUInt32(ReadOnlySpan<byte> bank, int offset) =>
        BinaryPrimitives.ReadUInt32LittleEndian(bank.Slice(offset, 4));

    private static ushort ReadUInt16(ReadOnlySpan<byte> bank, int offset) =>
        BinaryPrimitives.ReadUInt16LittleEndian(bank.Slice(offset, 2));
}
