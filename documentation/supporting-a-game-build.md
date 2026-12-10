# Supporting a game build

Ringtone6 refuses to touch a game whose ringtone bank isn't exactly where and what it expects. A game update that changes `audio.rpf` shows up as:

> Ringtone6 supports GTA VI build 1.0.2.1, and … does not match it.

This page explains how to collect the values for another build. Never weaken the checks to make an unknown build work.

## What a build needs

`SupportedBuild` in `src/Ringtone6.Core/Game/SupportedBuild.cs` holds one record per build:

| Value | 1.0.2.1 | How to find it |
| --- | --- | --- |
| `Version` | `1.0.2.1` | The game version from the game's manifest, also shown in error messages |
| `ArchiveLength` | 28,543,454,672 | The size of `audio.rpf` in bytes |
| `NestedArchiveOffset` | 28,184,424,448 | Where `sfx/core.streams.rpf` starts in `audio.rpf`. The first four bytes there must be `9FPR`. |
| `BankOffset` | 28,191,236,096 | The nested archive offset plus the bank entry's offset inside it |
| `BankLength` | 555,136 | The size of `cell_ringtone_synth_arp.awc` |
| `StockBankSha256` | `5F354CA0…98509E0` | SHA-256 of the stock bank |
| `SiblingStreamId`, `RingtoneStreamId` | `119d5e75`, `1d2445eb` | The two stream IDs in the bank header. See [Ringtone format](ringtone-format.md). |
| `PacketCount` | 984 | The number of ringtone packets |
| `PlayableFrames` | 942,545 | Frames the decoder plays for the ringtone stream |

## Collect the values

1. **Open the archive.** In [RPFViewer](https://github.com/itzdaimy/RPFViewer-VI), open the game folder and browse to `audio.rpf/sfx/core.streams.rpf/cell_ringtone_synth_arp.awc`. Play the second stream to confirm it's the default ringtone you hear in game.
2. **Extract the bank** and compute its SHA-256 with `Get-FileHash`. Its size is `BankLength`.
3. **Find the offsets.** RPFViewer's core library reports each entry's `Offset` relative to its parent archive, along with `Size`, `StoredSize`, and `IsEncrypted`. Add the nested archive's offset in `audio.rpf` to the bank's offset inside it. In-place replacement only works when the bank is stored uncompressed and unencrypted (`Size == StoredSize`, `IsEncrypted == false`). If either isn't true, the approach needs more work, so open an issue first.
4. **Confirm the offsets.** Read `BankLength` bytes at `BankOffset` from `audio.rpf`. They must start with `ADAT` and hash to the value from step 2. The four bytes at `NestedArchiveOffset` must be `9FPR`.
5. **Confirm the layout.** Call `RingtoneBank.FindRingtonePackets` on the extracted bank with your new record. It fails if the stream IDs, packet sizes, page structure, or packet count don't match. Every packet must start with `0xFC`, and `RingtoneFormat` must still describe the stream: CELT, 48 kHz stereo, 320-byte packets.
6. **Find the playable length.** RPFViewer's WAV export of the ringtone stream gives the decoded frame count. Use it for `PlayableFrames`.

## Add and test it

Today the code has a single `SupportedBuild.Current`. To replace the supported build, update its values. To support several builds at once, add a list of records and choose one by matching `ArchiveLength`, the `9FPR` header, and the stock bank hash. `RingtoneInstaller` already takes the build as a constructor parameter. The window currently creates it with `SupportedBuild.Current`.

Then:

1. Run `build.bat "<your game folder>"`. The game-folder check must pass.
2. Run the full [in-game checklist](building-and-testing.md#in-game-checklist) in both modes.
3. Open a pull request with the new values, the game build, the LarpCity version, and the in-game results. Don't attach game files.
