# Install modes

Ringtone6 has two ways to install a ringtone. Both write the same bank. They differ in which `audio.rpf` they write it to and in how the game is started.

## Ringtone6's folder

Everything Ringtone6 creates is in `%LOCALAPPDATA%\Ringtone6`:

| Path | Created by | Contents |
| --- | --- | --- |
| `state.json` | Both modes | LarpCity folder, selected mode, and each mode's current ringtone |
| `stock-ringtone.awc` | Both modes | Backup of the stock sound bank (555,136 bytes), verified by SHA-256 |
| `game\` | Safe mode | The safe game folder |
| `runner\` | Safe mode | The safe LarpCity launcher |

Ringtone6 never writes to your LarpCity folder or to your audio files.

## Normal mode

Normal mode writes the new bank into the installed `audio.rpf`, the one in the game folder named in LarpCity's `game-dir.txt`. Your regular launcher then plays the ringtone with your usual LarpCity setup, including VISE plugins and mods.

- Only the ringtone's 314,880 bytes of packet payload change. See [Ringtone format](ringtone-format.md#why-in-place-replacement-is-safe).
- Before its first write, Ringtone6 saves the stock bank to `stock-ringtone.awc`, but only if it matches the known stock SHA-256. Later writes and restores use that backup, which is checked against the hash again each time it's loaded.
- **Restore stock** writes the backup back. The installed archive is then identical to the original, and the window reports **Stock ringtone**.
- Repairing or updating the game replaces `audio.rpf` and removes the custom ringtone. If the build changes, Ringtone6 reports it as unsupported until the build is added. See [Supporting a game build](supporting-a-game-build.md).

## Safe mode

Safe mode builds a second game folder and a second launcher, both owned by Ringtone6. The installed game is only read.

### Safe game folder

`%LOCALAPPDATA%\Ringtone6\game` mirrors the installed game folder:

- `audio.rpf` is a real copy, and it's the only archive Ringtone6 writes to in Safe mode.
- Files larger than 128 MiB with the extensions `.rpf`, `.ttpf`, or `.xvd` are symbolic links to the installed game. Creating them needs Developer Mode or administrator rights.
- All other files, such as the executable and DLLs, are copied. They're copied again when their size or modified time changes.

The mirror is refreshed on every Safe mode apply, which is quick when nothing changed.

Ringtone6 reuses an existing `audio.rpf` copy when all of these are true:

- It's a regular file, not a link, with the same length as the installed archive.
- It matches the installed archive in 64 KiB samples at the start, at the nested archive header, at the end, and at 15 evenly spaced positions. Samples that overlap the sound bank are skipped.
- Its sound bank matches the stock bank everywhere outside the ringtone slots.

Otherwise it deletes the copy and copies the archive again. The copy needs the archive's size plus 1 GiB of free space. It writes to `audio.rpf.partial` with progress in the status line, renames the file when complete, and verifies it the same way.

### Safe launcher

`%LOCALAPPDATA%\Ringtone6\runner` is a minimal LarpCity folder. On every Safe mode apply, Ringtone6 copies these files from your LarpCity folder when they changed:

- `series-x.cmd`, `series-s.cmd`, `options.ini`, `controls.ini`, `BUILD.txt`, and `user.env` (removed if LarpCity has none)
- From `bin`: `larp.exe`, `launch.ps1`, `msvcp140.dll`, `vcruntime140.dll`, `vcruntime140_1.dll`, `D3D12\`, `dlss\`, `fsr\`, and `shader-replace\`

It then writes two files:

- `game-dir.txt` points to the safe game folder.
- `user.ps1`, which LarpCity's launcher runs before starting the game, shares your saves and shader cache and applies your own LarpCity settings:

  ```powershell
  $env:LARP_CACHE_DIR = '<LarpCity>\cache'
  $env:LARP_DATA_DIR = '<LarpCity>\data'
  $larpUserScript = '<LarpCity>\user.ps1'
  if (Test-Path -LiteralPath $larpUserScript -PathType Leaf) { . $larpUserScript }
  ```

The VISE loader, plugins, mods, and LarpCity's other tools are not copied, so the safe launcher starts the game without them. This matches the setup the ringtone was first proven on. Saves and the shader cache are shared through environment variables, not folder links, so deleting Ringtone6's folder can never delete them.

### Restoring and removing Safe mode

**Restore stock** writes the stock bank into the safe copy. To free the space, delete `%LOCALAPPDATA%\Ringtone6\game` and `runner`. The next Safe mode apply rebuilds them.

## state.json

```json
{
  "LarpDirectory": "C:\\Users\\you\\Downloads\\Larp",
  "Mode": "Normal",
  "NormalRingtone": { "Name": "my-ringtone.mp3", "AppliedAt": "2026-12-10T21:30:00+01:00" },
  "SafeRingtone": null
}
```

The file is only a convenience. The window reads the archive itself to decide whether the ringtone is stock, custom, or unknown, and uses the name from `state.json` only for display. A missing or damaged `state.json` is treated as empty.

## LarpCity discovery

Ringtone6 looks for LarpCity in the folder saved in `state.json`, then in `%USERPROFILE%\Downloads\Larp`. If neither works, it asks for the folder the first time the user chooses a file. A folder counts as LarpCity when it contains `bin\larp.exe` and `bin\launch.ps1`.
