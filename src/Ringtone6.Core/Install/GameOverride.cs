using Ringtone6.Core.Audio;
using Ringtone6.Core.Game;

namespace Ringtone6.Core.Install;

public static class GameOverride
{
    private const long LinkThreshold = 128L * 1024 * 1024;
    private const long FreeSpaceMargin = 1L * 1024 * 1024 * 1024;
    private const int SampleLength = 64 * 1024;
    private const int SpacedSampleCount = 16;
    private const int CopyBufferLength = 8 * 1024 * 1024;
    private static readonly string[] LinkedExtensions = [".rpf", ".ttpf", ".xvd"];

    public static void MirrorGameFiles(LarpSetup larp, RingtoneWorkspace workspace, CancellationToken cancellationToken)
    {
        var stock = new DirectoryInfo(larp.GameDirectory);
        foreach (var file in stock.EnumerateFiles("*", SearchOption.AllDirectories))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var relative = Path.GetRelativePath(stock.FullName, file.FullName);
            if (relative.Equals(LarpSetup.AudioArchiveName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var destination = Path.Combine(workspace.GameDirectory, relative);
            if (file.Length > LinkThreshold && LinkedExtensions.Contains(file.Extension, StringComparer.OrdinalIgnoreCase))
            {
                FileMirror.EnsureFileLink(destination, file.FullName);
            }
            else
            {
                FileMirror.CopyIfChanged(file, destination);
            }
        }
    }

    public static bool HasUsableArchive(LarpSetup larp, RingtoneWorkspace workspace, SupportedBuild build, byte[] stockBank)
    {
        var stock = new FileInfo(larp.StockArchivePath);
        var copy = new FileInfo(workspace.ArchivePath);
        if (!copy.Exists || copy.LinkTarget is not null || copy.Length != stock.Length)
        {
            return false;
        }

        using var stockStream = OpenForReading(stock.FullName);
        using var copyStream = OpenForReading(copy.FullName);
        foreach (var offset in SampleOffsets(stock.Length, build))
        {
            var length = (int)Math.Min(SampleLength, stock.Length - offset);
            if (!ReadAt(stockStream, offset, length).AsSpan().SequenceEqual(ReadAt(copyStream, offset, length)))
            {
                return false;
            }
        }

        return RingtoneBank.MatchesOutsideRingtone(ReadAt(copyStream, build.BankOffset, build.BankLength), stockBank, build);
    }

    public static async Task CopyArchiveAsync(
        LarpSetup larp,
        RingtoneWorkspace workspace,
        IProgress<RingtoneProgress>? progress,
        CancellationToken cancellationToken)
    {
        var stock = new FileInfo(larp.StockArchivePath);
        Directory.CreateDirectory(workspace.GameDirectory);
        File.Delete(workspace.ArchivePath);
        var drive = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(workspace.GameDirectory))!);
        if (drive.AvailableFreeSpace < stock.Length + FreeSpaceMargin)
        {
            throw new RingtoneException(
                $"Ringtone6 needs {FormatGigabytes(stock.Length + FreeSpaceMargin)} free on {drive.Name} for its copy of audio.rpf.");
        }

        var partial = workspace.ArchivePath + ".partial";
        try
        {
            await using (var input = new FileStream(stock.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete,
                CopyBufferLength, FileOptions.Asynchronous | FileOptions.SequentialScan))
            await using (var output = new FileStream(partial, FileMode.Create, FileAccess.Write, FileShare.None,
                CopyBufferLength, FileOptions.Asynchronous | FileOptions.SequentialScan))
            {
                output.SetLength(input.Length);
                var buffer = new byte[CopyBufferLength];
                var copied = 0L;
                var reportedPercent = -1;
                int read;
                while ((read = await input.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) > 0)
                {
                    await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
                    copied += read;
                    var percent = (int)(copied * 100 / input.Length);
                    if (percent != reportedPercent)
                    {
                        reportedPercent = percent;
                        progress?.Report(new RingtoneProgress(
                            $"Copying audio.rpf for Ringtone6 ({FormatGigabytes(copied)} of {FormatGigabytes(input.Length)})…",
                            copied / (double)input.Length));
                    }
                }

                if (copied != input.Length)
                {
                    throw new IOException("The game's audio.rpf changed while Ringtone6 was copying it.");
                }

                await output.FlushAsync(cancellationToken).ConfigureAwait(false);
            }

            File.Move(partial, workspace.ArchivePath, overwrite: true);
        }
        catch
        {
            FileMirror.DeleteIfPresent(partial);
            throw;
        }
    }

    private static IEnumerable<long> SampleOffsets(long length, SupportedBuild build)
    {
        var offsets = new List<long> { 0, build.NestedArchiveOffset, Math.Max(0, length - SampleLength) };
        for (var index = 1; index < SpacedSampleCount; index++)
        {
            offsets.Add(length / SpacedSampleCount * index);
        }

        return offsets.Where(offset => offset + SampleLength <= build.BankOffset || offset >= build.BankOffset + build.BankLength);
    }

    private static FileStream OpenForReading(string path) =>
        new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

    internal static byte[] ReadAt(Stream stream, long offset, int length)
    {
        var buffer = new byte[length];
        stream.Position = offset;
        stream.ReadExactly(buffer);
        return buffer;
    }

    private static string FormatGigabytes(long bytes) => $"{bytes / (1024.0 * 1024 * 1024):0.0} GB";
}
