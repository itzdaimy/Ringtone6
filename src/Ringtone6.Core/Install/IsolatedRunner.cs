using System.Text;
using Ringtone6.Core.Game;

namespace Ringtone6.Core.Install;

public static class IsolatedRunner
{
    private static readonly string[] RootFiles = ["series-x.cmd", "series-s.cmd", "options.ini", "controls.ini", "BUILD.txt", "user.env"];
    private static readonly string[] BinEntries =
        ["larp.exe", "launch.ps1", "msvcp140.dll", "vcruntime140.dll", "vcruntime140_1.dll", "D3D12", "dlss", "fsr", "shader-replace"];

    public static void Sync(LarpSetup larp, RingtoneWorkspace workspace)
    {
        var runner = workspace.RunnerDirectory;
        Directory.CreateDirectory(Path.Combine(runner, "bin"));
        foreach (var name in RootFiles)
        {
            var source = new FileInfo(Path.Combine(larp.Directory, name));
            var destination = Path.Combine(runner, name);
            if (source.Exists)
            {
                FileMirror.CopyIfChanged(source, destination);
            }
            else
            {
                File.Delete(destination);
            }
        }

        foreach (var name in BinEntries)
        {
            var source = Path.Combine(larp.Directory, "bin", name);
            var destination = Path.Combine(runner, "bin", name);
            if (Directory.Exists(source))
            {
                FileMirror.MirrorDirectory(source, destination);
            }
            else if (File.Exists(source))
            {
                FileMirror.CopyIfChanged(new FileInfo(source), destination);
            }
        }

        if (!File.Exists(workspace.LauncherPath))
        {
            throw new RingtoneException($"LarpCity at {larp.Directory} has no series-x.cmd to start the game with.");
        }

        WriteIfChanged(Path.Combine(runner, "game-dir.txt"), workspace.GameDirectory + Environment.NewLine);
        WriteIfChanged(Path.Combine(runner, "user.ps1"), CreateUserScript(larp));
    }

    private static string CreateUserScript(LarpSetup larp)
    {
        var script = new StringBuilder();
        script.AppendLine($"$env:LARP_CACHE_DIR = {Quote(Path.Combine(larp.Directory, "cache"))}");
        script.AppendLine($"$env:LARP_DATA_DIR = {Quote(Path.Combine(larp.Directory, "data"))}");
        script.AppendLine($"$larpUserScript = {Quote(Path.Combine(larp.Directory, "user.ps1"))}");
        script.AppendLine("if (Test-Path -LiteralPath $larpUserScript -PathType Leaf) { . $larpUserScript }");
        return script.ToString();
    }

    private static string Quote(string value) => $"'{value.Replace("'", "''")}'";

    private static void WriteIfChanged(string path, string content)
    {
        if (!File.Exists(path) || File.ReadAllText(path) != content)
        {
            File.WriteAllText(path, content);
        }
    }
}
