using Ringtone6.Core.Audio;
using Ringtone6.Core.Game;

namespace Ringtone6.Core.Install;

public sealed record RingtoneResult(string Name, bool Trimmed, string LauncherPath);

public enum RingtoneStatus
{
    Stock,
    Custom,
    NotPrepared,
    Unknown,
}

public sealed record RingtoneDescription(RingtoneStatus Status, string? Name, string LauncherPath);

public sealed class RingtoneInstaller(RingtoneWorkspace workspace, SupportedBuild build)
{
    private const string UnchangedNote = "Your current ringtone is unchanged.";

    public RingtoneWorkspace Workspace => workspace;

    public SupportedBuild Build => build;

    public Task<RingtoneResult> ApplyAsync(
        string audioPath,
        LarpSetup larp,
        RingtoneMode mode,
        IProgress<RingtoneProgress>? progress = null,
        CancellationToken cancellationToken = default) => GuardAsync(async () =>
    {
        var name = Path.GetFileName(audioPath);
        EnsureSeparateFolders(larp);
        progress?.Report(new RingtoneProgress("Checking the game's ringtone…"));
        var stockBank = LoadStockBank(larp);
        progress?.Report(new RingtoneProgress($"Converting {name}…"));
        var clip = RingtoneClip.Read(audioPath, build, cancellationToken);
        var packets = OpusCodecs.EncodeRingtone(clip.Samples, build.PacketCount);
        var bank = RingtoneBank.CreateReplacement(stockBank, packets, build);
        RingtoneBank.Validate(bank, stockBank, build);
        if (mode == RingtoneMode.Safe)
        {
            await PrepareSafeCopyAsync(larp, stockBank, progress, cancellationToken).ConfigureAwait(false);
        }

        cancellationToken.ThrowIfCancellationRequested();
        progress?.Report(new RingtoneProgress("Installing the ringtone…"));
        ReplaceBank(workspace.ArchivePathFor(mode, larp), bank, stockBank);
        SaveRingtone(larp, mode, new AppliedRingtone(name, DateTimeOffset.Now));
        return new RingtoneResult(name, clip.Trimmed, workspace.LauncherPathFor(mode, larp));
    });

    public Task RestoreAsync(LarpSetup larp, RingtoneMode mode, IProgress<RingtoneProgress>? progress = null) => GuardAsync(() =>
    {
        EnsureSeparateFolders(larp);
        progress?.Report(new RingtoneProgress("Restoring the stock ringtone…"));
        var stockBank = LoadStockBank(larp);
        var archive = workspace.ArchivePathFor(mode, larp);
        if (mode == RingtoneMode.Normal || File.Exists(archive))
        {
            ReplaceBank(archive, stockBank, stockBank);
        }

        SaveRingtone(larp, mode, null);
        return Task.FromResult(true);
    });

    public RingtoneDescription Describe(LarpSetup larp, RingtoneMode mode)
    {
        var launcher = workspace.LauncherPathFor(mode, larp);
        var archive = workspace.ArchivePathFor(mode, larp);
        if (mode == RingtoneMode.Safe && !File.Exists(archive))
        {
            return new RingtoneDescription(RingtoneStatus.NotPrepared, null, launcher);
        }

        try
        {
            using var stream = OpenForReading(archive);
            var bank = GameOverride.ReadAt(stream, build.BankOffset, build.BankLength);
            if (RingtoneBank.IsStock(bank, build))
            {
                return new RingtoneDescription(RingtoneStatus.Stock, null, launcher);
            }

            if (ReadStockBackup() is { } stockBank && RingtoneBank.MatchesOutsideRingtone(bank, stockBank, build))
            {
                var name = RingtoneState.Load(workspace.StatePath).RingtoneFor(mode)?.Name;
                return new RingtoneDescription(RingtoneStatus.Custom, name, launcher);
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
        {
        }

        return new RingtoneDescription(RingtoneStatus.Unknown, null, launcher);
    }

    private async Task PrepareSafeCopyAsync(LarpSetup larp, byte[] stockBank, IProgress<RingtoneProgress>? progress, CancellationToken cancellationToken)
    {
        progress?.Report(new RingtoneProgress("Preparing the safe game folder…"));
        GameOverride.MirrorGameFiles(larp, workspace, cancellationToken);
        if (!GameOverride.HasUsableArchive(larp, workspace, build, stockBank))
        {
            await GameOverride.CopyArchiveAsync(larp, workspace, progress, cancellationToken).ConfigureAwait(false);
            if (!GameOverride.HasUsableArchive(larp, workspace, build, stockBank))
            {
                throw new RingtoneException($"Ringtone6's copy of audio.rpf did not match the game's archive. {UnchangedNote}");
            }
        }

        IsolatedRunner.Sync(larp, workspace);
    }

    private void ReplaceBank(string archivePath, byte[] bank, byte[] stockBank) =>
        ArchivePatcher.ReplaceBank(archivePath, build.BankOffset, bank,
            current => RingtoneBank.MatchesOutsideRingtone(current, stockBank, build));

    private byte[] LoadStockBank(LarpSetup larp)
    {
        var archive = new FileInfo(larp.StockArchivePath);
        byte[] installed;
        using (var stream = OpenForReading(archive.FullName))
        {
            if (stream.Length != build.ArchiveLength ||
                !GameOverride.ReadAt(stream, build.NestedArchiveOffset, 4).AsSpan().SequenceEqual("9FPR"u8))
            {
                throw UnsupportedBuild(archive.FullName);
            }

            installed = GameOverride.ReadAt(stream, build.BankOffset, build.BankLength);
        }

        if (RingtoneBank.IsStock(installed, build))
        {
            SaveStockBackup(installed);
            return installed;
        }

        if (ReadStockBackup() is { } backup && RingtoneBank.MatchesOutsideRingtone(installed, backup, build))
        {
            return backup;
        }

        throw UnsupportedBuild(archive.FullName);
    }

    private byte[]? ReadStockBackup()
    {
        if (!File.Exists(workspace.StockBankPath))
        {
            return null;
        }

        var backup = File.ReadAllBytes(workspace.StockBankPath);
        return RingtoneBank.IsStock(backup, build) ? backup : null;
    }

    private void SaveStockBackup(byte[] stockBank)
    {
        if (ReadStockBackup() is not null)
        {
            return;
        }

        Directory.CreateDirectory(workspace.Root);
        var temporary = workspace.StockBankPath + ".tmp";
        File.WriteAllBytes(temporary, stockBank);
        File.Move(temporary, workspace.StockBankPath, overwrite: true);
    }

    private void SaveRingtone(LarpSetup larp, RingtoneMode mode, AppliedRingtone? ringtone)
    {
        try
        {
            var state = RingtoneState.Load(workspace.StatePath) with { LarpDirectory = larp.Directory, Mode = mode };
            state.WithRingtone(mode, ringtone).Save(workspace.StatePath);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
        }
    }

    private void EnsureSeparateFolders(LarpSetup larp)
    {
        if (FileMirror.SamePath(larp.GameDirectory, workspace.GameDirectory))
        {
            throw new RingtoneException(
                "LarpCity points to Ringtone6's safe game folder. Run configure.cmd in LarpCity and pick the GTA VI game folder.");
        }
    }

    private RingtoneException UnsupportedBuild(string archivePath) =>
        new($"Ringtone6 supports GTA VI build {build.Version}, and {archivePath} does not match it. {UnchangedNote}");

    private static FileStream OpenForReading(string path) =>
        new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

    private static async Task<T> GuardAsync<T>(Func<Task<T>> action)
    {
        try
        {
            return await action().ConfigureAwait(false);
        }
        catch (IOException error) when (ArchivePatcher.IsSharingViolation(error))
        {
            throw new RingtoneException($"Close the game before changing the ringtone. {UnchangedNote}", error);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            throw new RingtoneException($"{error.Message} {UnchangedNote}", error);
        }
    }
}
