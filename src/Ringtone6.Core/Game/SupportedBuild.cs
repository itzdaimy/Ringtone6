namespace Ringtone6.Core.Game;

public sealed record SupportedBuild(
    string Version,
    long ArchiveLength,
    long NestedArchiveOffset,
    long BankOffset,
    int BankLength,
    string StockBankSha256,
    uint SiblingStreamId,
    uint RingtoneStreamId,
    int PacketCount,
    int PlayableFrames)
{
    public static SupportedBuild Current { get; } = new(
        "1.0.2.1",
        28_543_454_672,
        28_184_424_448,
        28_184_424_448 + 6_811_648,
        555_136,
        "5F354CA01F42F13626EF3F0589CF6A12CC74D81B132DC5D039BE33A2498509E0",
        0x119D5E75,
        0x1D2445EB,
        984,
        942_545);

    public TimeSpan PlayableDuration => TimeSpan.FromSeconds(PlayableFrames / (double)RingtoneFormat.SampleRate);
}
