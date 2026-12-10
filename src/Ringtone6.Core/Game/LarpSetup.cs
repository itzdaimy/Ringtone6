namespace Ringtone6.Core.Game;

public sealed record LarpSetup(string Directory, string GameDirectory)
{
    public const string GameExecutableName = "game_scarlett_master.exe";
    public const string AudioArchiveName = "audio.rpf";

    public static string DefaultDirectory { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads", "Larp");

    public string StockArchivePath => Path.Combine(GameDirectory, AudioArchiveName);

    public static bool LooksLikeLarp(string? directory) =>
        !string.IsNullOrWhiteSpace(directory) &&
        File.Exists(Path.Combine(directory, "bin", "larp.exe")) &&
        File.Exists(Path.Combine(directory, "bin", "launch.ps1"));

    public static LarpSetup Open(string directory)
    {
        directory = Path.GetFullPath(directory);
        if (!LooksLikeLarp(directory))
        {
            throw new RingtoneException($"{directory} is not a LarpCity folder. Select the folder that contains series-x.cmd.");
        }

        var gameDirectoryFile = Path.Combine(directory, "game-dir.txt");
        var configured = File.Exists(gameDirectoryFile) ? File.ReadLines(gameDirectoryFile).FirstOrDefault()?.Trim() : null;
        if (string.IsNullOrEmpty(configured))
        {
            throw new RingtoneException("LarpCity has no game folder yet. Run configure.cmd in your LarpCity folder first.");
        }

        var gameDirectory = Path.GetFullPath(configured);
        if (!File.Exists(Path.Combine(gameDirectory, GameExecutableName)))
        {
            throw new RingtoneException($"LarpCity points to {gameDirectory}, which has no GTA VI game. Run configure.cmd in your LarpCity folder again.");
        }

        if (!File.Exists(Path.Combine(gameDirectory, AudioArchiveName)))
        {
            throw new RingtoneException($"The GTA VI folder {gameDirectory} has no {AudioArchiveName}.");
        }

        return new LarpSetup(directory, gameDirectory);
    }
}
