# Ringtone6

[![Build](https://github.com/itzdaimy/Ringtone6/actions/workflows/build.yml/badge.svg)](https://github.com/itzdaimy/Ringtone6/actions/workflows/build.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

Ringtone6 sets your own audio as the default ringtone on the in-game phone in Grand Theft Auto VI. Pick a WAV or MP3 file in a small Windows app, start the game, and the phone rings with your sound.

![The Ringtone6 window showing the stock ringtone in the installed game](documentation/images/ringtone6-window.png)

## Features

- **One click.** Choose an audio file and Ringtone6 converts and installs it immediately. The status line shows the result or tells you exactly what went wrong.
- **Two modes.** Normal mode changes the ringtone in your installed game, so your regular LarpCity launcher plays it. Safe mode builds a separate copy of the game with its own launcher and leaves your installation untouched.
- **Restore any time.** **Restore stock** puts the game's original ringtone back, byte for byte.
- **Safe writes.** The new ringtone is fully converted and checked before anything is written. If a step fails, your current ringtone stays in place.
- **Matches the game's format.** Audio is encoded the same way as the stock ringtone: 48 kHz stereo Opus at 128 kbps in exactly the same packet layout. Nothing else in the game files moves.

## Requirements

- Windows 10 or 11, x64, with the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/10.0).
- GTA VI build **1.0.2.1** with the Xbox Series archive layout, set up to run through [LarpCity](https://github.com/larpcity/larp/releases). Ringtone6 reads the game folder from LarpCity's `game-dir.txt`.
- For MP3 files: Windows Media Foundation. It is included with Windows. On Windows N editions, install the Media Feature Pack. WAV files work without it.
- For Safe mode: about 28 GB of free space (as Windows reports it) for the copy of `audio.rpf`, and [Developer Mode](https://learn.microsoft.com/en-us/windows/apps/get-started/enable-your-device-for-development) turned on so Ringtone6 can link the other game files instead of copying them.

## Get Ringtone6

Download the latest `Ringtone6-win-x64.zip` from [Releases](https://github.com/itzdaimy/Ringtone6/releases), extract it anywhere, and run `Ringtone6.exe`. Keep the extracted files together.

To build it yourself, see [Build from source](#build-from-source).

## Set a ringtone

1. **Close the game.** Ringtone6 cannot change the ringtone while the game is running.
2. Open Ringtone6. It finds LarpCity in your saved folder or in `%USERPROFILE%\Downloads\Larp`. If it can't find it, it asks for the LarpCity folder the first time you choose a file.
3. Choose a mode. **Safe mode** is the toggle at the top right. When it's off, you're in Normal mode.
4. Click **Choose audio file…** and pick a WAV or MP3 file.
5. Wait for the status line to report the new ringtone, then start the game with the launcher it names. **Show launcher** opens that folder.
6. In game, open the phone's ringtone setting to preview it, or wait for an incoming call.

The ringtone slot is **19.6 seconds** long. Longer files are trimmed to their first 19.6 seconds and fade out over the last half second. Shorter files play once, followed by silence for the rest of the slot.

Choose another file at any time to replace the ringtone again. If you cancel the file picker, nothing changes.

## Normal mode and Safe mode

| | Normal mode | Safe mode |
| --- | --- | --- |
| What changes | The default ringtone inside your installed `audio.rpf`. Only the ringtone audio packets are rewritten. | A separate copy of `audio.rpf` in `%LOCALAPPDATA%\Ringtone6\game`. Your installed game is not modified. |
| How to play | Your regular LarpCity `series-x.cmd` or `series-s.cmd` | `%LOCALAPPDATA%\Ringtone6\runner\series-x.cmd` or `series-s.cmd` |
| First use | Instant | Copies the 26.6 GB `audio.rpf` once, with progress in the status line |
| Saves and shader cache | Your regular LarpCity folders | Shared with your regular LarpCity folders |
| LarpCity plugins (VISE, mods) | Loaded as usual | Not loaded. The safe launcher copies only LarpCity's core files. |
| Undo | **Restore stock** | **Restore stock**, or delete `%LOCALAPPDATA%\Ringtone6` |

Each mode keeps its own ringtone. Switching modes doesn't change either game.

## Restore the stock ringtone

Close the game, select the mode you want to restore, and click **Restore stock**. Ringtone6 writes back the original ringtone bank, which it verified against its known SHA-256 before saving the backup. After a Normal mode restore, your installed `audio.rpf` is identical to the original.

To remove Ringtone6 completely:

1. In Normal mode, click **Restore stock** if the installed game has a custom ringtone.
2. Delete `%LOCALAPPDATA%\Ringtone6`. This removes the safe game copy, the safe launcher, the stock backup, and Ringtone6's settings. Your saves are in your LarpCity folder and are not affected.
3. Delete the folder where you extracted Ringtone6.

If you repair or update the game while a custom ringtone is installed in Normal mode, the game files are replaced and the ringtone returns to stock.

## Troubleshooting

| Message or symptom | What to do |
| --- | --- |
| *Close the game before changing the ringtone.* | The game, or another program, has `audio.rpf` open. Close the game and try again. |
| *Ringtone6 supports GTA VI build 1.0.2.1, and … does not match it.* | Your game build is not supported yet. See [Supporting a game build](documentation/supporting-a-game-build.md). |
| *… is not a LarpCity folder.* | Select the folder that contains `series-x.cmd` and the `bin` folder. |
| *LarpCity has no game folder yet.* | Run `configure.cmd` in your LarpCity folder and pick your GTA VI game folder. |
| *… could not be read as audio.* | The file is damaged or not really a WAV or MP3. For MP3 on Windows N, install the Media Feature Pack. |
| *Windows did not allow Ringtone6 to link the game files.* | Turn on Developer Mode in Windows Settings, then choose the file again. |
| *Ringtone6 needs … free on … for its copy of audio.rpf.* | Free up space on that drive, or use Normal mode. |
| The window shows **Unrecognized ringtone** | The archive's ringtone bank matches neither the stock ringtone nor one Ringtone6 wrote. Another tool may have changed it, or the game build differs. |
| The game still plays the old ringtone | Start the game with the launcher for the mode you used. In Safe mode, that's the launcher under `%LOCALAPPDATA%\Ringtone6\runner`, not your regular LarpCity launcher. |

## How it works

The default ringtone is stream `1d2445eb` inside `audio.rpf/sfx/core.streams.rpf/cell_ringtone_synth_arp.awc`. It holds 984 Opus packets of exactly 320 bytes each. Ringtone6 decodes your file to 48 kHz stereo and encodes it as Opus packets of exactly the same size. It writes them into the same slots in a copy of the stock sound bank, checks that nothing outside the ringtone changed and that every packet decodes, then writes the bank back in place. Because no sizes or offsets change, the archive's table of contents stays untouched.

The [documentation](documentation/README.md) covers the format, both install modes, and the code in detail.

## Build from source

Use Windows x64 with the [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0).

```powershell
git clone https://github.com/itzdaimy/Ringtone6.git
cd Ringtone6
.\build.bat
.\bin\latest\Ringtone6.exe
```

`build.bat` checks formatting, runs the checks, and publishes the app to `bin\latest`. Pass your game folder to also run the checks against your real stock ringtone, read-only:

```powershell
.\build.bat "C:\Games\Grand Theft Auto VI\game"
```

| Path | Purpose |
| --- | --- |
| `src/Ringtone6.App/` | WPF window |
| `src/Ringtone6.Core/` | Audio conversion, sound bank handling, and installation |
| `tests/Ringtone6.Checks/` | Behavior checks, plus optional checks against a real game folder |
| `documentation/` | How Ringtone6 works, for contributors |

## Documentation

- [How Ringtone6 works](documentation/how-it-works.md): the apply flow and the role of each component
- [Ringtone format](documentation/ringtone-format.md): where the ringtone lives and how its sound bank is laid out
- [Install modes](documentation/install-modes.md): what Normal and Safe mode write, and how restoring works
- [Building and testing](documentation/building-and-testing.md): checks, CI, the in-game test checklist, and releases
- [Supporting a game build](documentation/supporting-a-game-build.md): how to add the values for another GTA VI build

## Contributing

Bug reports and pull requests are welcome. Read [CONTRIBUTING.md](CONTRIBUTING.md) first. Report security issues privately, as described in [SECURITY.md](SECURITY.md).

## License

Ringtone6's code is available under the [MIT License](LICENSE). See [third-party notices](THIRD_PARTY_NOTICES.md) for the licenses of its dependencies.

Ringtone6 is an independent project. It is not affiliated with or endorsed by Rockstar Games or Take-Two Interactive. It contains no game files. Bring your own. Grand Theft Auto VI and its assets belong to their respective rights holders.
