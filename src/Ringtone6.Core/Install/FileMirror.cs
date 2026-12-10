namespace Ringtone6.Core.Install;

internal static class FileMirror
{
    public static void CopyIfChanged(FileInfo source, string destination)
    {
        var existing = new FileInfo(destination);
        if (existing.Exists && existing.LinkTarget is null &&
            existing.Length == source.Length && existing.LastWriteTimeUtc == source.LastWriteTimeUtc)
        {
            return;
        }

        if (existing.Exists && existing.LinkTarget is not null)
        {
            existing.Delete();
        }

        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        source.CopyTo(destination, overwrite: true);
    }

    public static void MirrorDirectory(string source, string destination)
    {
        foreach (var file in new DirectoryInfo(source).EnumerateFiles("*", SearchOption.AllDirectories))
        {
            CopyIfChanged(file, Path.Combine(destination, Path.GetRelativePath(source, file.FullName)));
        }
    }

    public static void EnsureFileLink(string destination, string target)
    {
        var existing = new FileInfo(destination);
        if (existing.LinkTarget is { } current && SamePath(current, target))
        {
            return;
        }

        if (existing.Exists || existing.LinkTarget is not null)
        {
            existing.Delete();
        }

        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        try
        {
            File.CreateSymbolicLink(destination, target);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new RingtoneException(
                "Windows did not allow Ringtone6 to link the game files. Turn on Developer Mode in Windows Settings, then choose the file again.",
                error);
        }
    }

    public static bool SamePath(string first, string second) =>
        string.Equals(
            Path.TrimEndingDirectorySeparator(Path.GetFullPath(first)),
            Path.TrimEndingDirectorySeparator(Path.GetFullPath(second)),
            StringComparison.OrdinalIgnoreCase);

    public static void DeleteIfPresent(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
        }
    }
}
