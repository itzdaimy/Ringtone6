# How Ringtone6 works

Ringtone6 replaces the audio of one stream in one sound bank. Everything else exists to do that safely: it finds the right game, proves the bank is the one it expects, prepares the new audio completely, and only then writes it.

## Applying a ringtone

When the user picks a file, `RingtoneInstaller.ApplyAsync` runs these steps in order. Nothing is written to a game archive before step 7.

1. **Find the game.** `LarpSetup.Open` checks the LarpCity folder (`bin\larp.exe`, `bin\launch.ps1`) and reads the game folder from `game-dir.txt`. The game folder must contain `game_scarlett_master.exe` and `audio.rpf`. LarpCity must not point at Ringtone6's own safe copy.
2. **Load the stock bank.** Ringtone6 reads the sound bank at its known offset in the installed `audio.rpf`. The archive length, the nested archive's `9FPR` header, and the bank's SHA-256 must all match `SupportedBuild`. If the installed bank already holds a Ringtone6 ringtone (Normal mode), Ringtone6 uses its verified backup of the stock bank instead. The first stock bank it sees is saved as that backup.
3. **Decode the audio.** `RingtoneClip.Read` decodes the file to 48 kHz stereo 16-bit samples. It fills 942,545 playable frames, trims longer audio with a 0.5 s fade-out, and leaves silence after shorter audio.
4. **Encode.** `OpusCodecs.EncodeRingtone` produces 984 CELT Opus packets of exactly 320 bytes, each starting with the stock header byte `0xFC`.
5. **Build and validate the bank.** `RingtoneBank.CreateReplacement` copies the stock bank and writes the packets into the ringtone's slots. `RingtoneBank.Validate` confirms that every byte outside those slots matches the stock bank and that every packet decodes to a full 960-frame frame.
6. **Prepare Safe mode** (Safe mode only). Ringtone6 links the game files, makes or reuses its copy of `audio.rpf`, and syncs its launcher. See [Install modes](install-modes.md).
7. **Write.** `ArchivePatcher.ReplaceBank` opens the target archive exclusively. It checks that the bank currently in it is stock or Ringtone6's own, writes the new bank, flushes it to disk, and reads it back. If the write or read-back fails, it writes the previous bank back.
8. **Remember.** The file name and time are saved in `state.json` for the mode used.

**Restore stock** runs steps 1, 2, and 7 with the stock bank as the replacement.

## Components

| File | Responsibility |
| --- | --- |
| `Core/Game/SupportedBuild.cs` | Offsets, sizes, stream IDs, and the stock hash for the supported game build |
| `Core/Game/RingtoneFormat.cs` | The fixed audio format: 48 kHz, stereo, 960 frames and 320 bytes per packet, header byte `0xFC` |
| `Core/Game/LarpSetup.cs` | Finds and validates the LarpCity folder and the game folder it points to |
| `Core/Audio/RingtoneClip.cs` | Decodes WAV and MP3, converts to stereo, resamples to 48 kHz, trims, and fades |
| `Core/Audio/OpusCodecs.cs` | Creates the Concentus encoder and decoder with the stock settings and encodes the clip |
| `Core/Audio/RingtoneBank.cs` | Finds the packet slots in the bank, builds a replacement, and validates it |
| `Core/Install/RingtoneInstaller.cs` | Runs apply and restore, manages the stock backup, and describes the current ringtone |
| `Core/Install/ArchivePatcher.cs` | Exclusive in-place write with read-back and rollback |
| `Core/Install/GameOverride.cs` | Safe mode game folder: links, the archive copy, and copy verification |
| `Core/Install/IsolatedRunner.cs` | Safe mode launcher: copies LarpCity's core files and writes `game-dir.txt` and `user.ps1` |
| `Core/Install/FileMirror.cs` | Copy-if-changed, symbolic links, and path comparison helpers |
| `Core/Install/RingtoneWorkspace.cs` | Paths under `%LOCALAPPDATA%\Ringtone6` and per-mode archive and launcher paths |
| `Core/Install/RingtoneState.cs` | `state.json`: LarpCity folder, current mode, and each mode's ringtone |
| `App/MainWindow.xaml(.cs)` | The window, dialogs, progress, and status messages |

## Audio decoding

WAV files with PCM or IEEE float samples are read by NAudio's managed `WaveFileReader`, so they don't depend on Windows media components. MP3 files, and WAV files with compressed encodings, are decoded by Windows Media Foundation through `MediaFoundationReader`.

All audio then goes through the same managed pipeline. Mono becomes stereo. For more than two channels, the first two (front left and right) are kept. Audio at any other rate is resampled to 48 kHz with NAudio's WDL resampler, and samples are converted to 16-bit with clipping.

## Showing the current ringtone

`RingtoneInstaller.Describe` reads the bank from the active mode's archive and reports:

- **Stock** when the bank matches the stock SHA-256
- **Custom** when it differs only inside the ringtone slots, with the name from `state.json`
- **Not prepared** in Safe mode before the safe copy exists
- **Unknown** for anything else, such as another build or a bank changed by another tool

The window uses this to choose the headline, the hint, and whether **Restore stock** is enabled. Because it reads the archive rather than trusting `state.json`, the window stays correct if the game is repaired or updated.

## Errors

Every problem the user can act on is a `RingtoneException`, and its message appears in the status line. The installer turns file-sharing violations into "Close the game before changing the ringtone." Other I/O, permission, and format errors raised before the write become messages that end with "Your current ringtone is unchanged." `ArchivePatcher` reports whether its rollback succeeded.

The installer runs on a background task. Closing the window during work cancels it at the next safe point. The Safe mode copy can be cancelled. It writes to `audio.rpf.partial` and renames the file only when the copy is complete, so a cancelled or failed copy never leaves a truncated `audio.rpf`. The final bank write is short and is never interrupted.

## Rules for changes

- Never write to an archive before the new bank is complete and validated.
- Never write to an archive whose current bank isn't recognized.
- Never change anything outside the ringtone's packet payloads.
- Keep the stock backup verified by hash, and never overwrite a valid backup.
- Never modify the user's audio file or anything in their LarpCity folder.
