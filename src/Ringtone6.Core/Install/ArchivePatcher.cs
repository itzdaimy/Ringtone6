namespace Ringtone6.Core.Install;

public static class ArchivePatcher
{
    public static void ReplaceBank(string archivePath, long offset, byte[] replacement, Func<byte[], bool> isRecognizedBank)
    {
        using var archive = OpenForWriting(archivePath);
        if (archive.Length < offset + replacement.Length)
        {
            throw new RingtoneException("Ringtone6's copy of audio.rpf is incomplete. Choose the file again to rebuild it.");
        }

        var previous = GameOverride.ReadAt(archive, offset, replacement.Length);
        if (!isRecognizedBank(previous))
        {
            throw new RingtoneException("Ringtone6's copy of audio.rpf has an unexpected sound bank. Choose the file again to rebuild it.");
        }

        try
        {
            WriteAt(archive, offset, replacement);
            if (!GameOverride.ReadAt(archive, offset, replacement.Length).AsSpan().SequenceEqual(replacement))
            {
                throw new IOException("The new ringtone did not read back correctly.");
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            var restored = TryRestore(archive, offset, previous);
            throw new RingtoneException(
                restored
                    ? $"Writing the new ringtone failed: {error.Message} The previous ringtone is still in place."
                    : $"Writing the new ringtone failed: {error.Message} Choose a file again before playing.",
                error);
        }
    }

    public static bool IsSharingViolation(IOException error) => (error.HResult & 0xFFFF) is 32 or 33;

    private static FileStream OpenForWriting(string archivePath)
    {
        try
        {
            return new FileStream(archivePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        }
        catch (IOException error) when (IsSharingViolation(error))
        {
            throw new RingtoneException("Close the game before changing the ringtone. Your current ringtone is unchanged.", error);
        }
        catch (UnauthorizedAccessException error)
        {
            throw new RingtoneException($"Ringtone6 is not allowed to write {archivePath}.", error);
        }
    }

    private static void WriteAt(FileStream archive, long offset, byte[] data)
    {
        archive.Position = offset;
        archive.Write(data);
        archive.Flush(flushToDisk: true);
    }

    private static bool TryRestore(FileStream archive, long offset, byte[] previous)
    {
        try
        {
            WriteAt(archive, offset, previous);
            return GameOverride.ReadAt(archive, offset, previous.Length).AsSpan().SequenceEqual(previous);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return false;
        }
    }
}
