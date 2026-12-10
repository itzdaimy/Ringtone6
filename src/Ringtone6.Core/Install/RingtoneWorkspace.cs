using Ringtone6.Core.Game;

namespace Ringtone6.Core.Install;

public sealed record RingtoneWorkspace(string Root)
{
    public static RingtoneWorkspace Default { get; } = new(
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Ringtone6"));

    public string GameDirectory => Path.Combine(Root, "game");

    public string RunnerDirectory => Path.Combine(Root, "runner");

    public string ArchivePath => Path.Combine(GameDirectory, LarpSetup.AudioArchiveName);

    public string LauncherPath => Path.Combine(RunnerDirectory, "series-x.cmd");

    public string StockBankPath => Path.Combine(Root, "stock-ringtone.awc");

    public string StatePath => Path.Combine(Root, "state.json");

    public string ArchivePathFor(RingtoneMode mode, LarpSetup larp) =>
        mode == RingtoneMode.Safe ? ArchivePath : larp.StockArchivePath;

    public string LauncherPathFor(RingtoneMode mode, LarpSetup larp) =>
        mode == RingtoneMode.Safe ? LauncherPath : Path.Combine(larp.Directory, "series-x.cmd");
}
