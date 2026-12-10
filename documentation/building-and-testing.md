# Building and testing

## Prerequisites

- Windows x64
- The [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0). `global.json` accepts any 10.0 feature band from 10.0.100.
- Optional: your own GTA VI build 1.0.2.1 for the game-folder check and in-game testing

## Build

```powershell
.\build.bat
```

`build.bat` runs the same steps as CI:

1. Restore NuGet packages.
2. Verify formatting with `dotnet format --verify-no-changes`. Run `dotnet format Ringtone6.slnx` to fix what it reports.
3. Build in Release. `Directory.Build.props` treats warnings as errors.
4. Run the checks.
5. Publish a framework-dependent win-x64 app to `bin\latest`, and confirm the executable, license, and notices are present.

To also run the checks against a real game folder, pass it as the first argument. The game files are only read.

```powershell
.\build.bat "C:\Games\Grand Theft Auto VI\game"
```

## Checks

`tests/Ringtone6.Checks` is a small console program. Each check prints `PASS` or `FAIL`, and the exit code is non-zero if any check fails. You can run it on its own:

```powershell
dotnet run --project tests/Ringtone6.Checks -c Release
dotnet run --project tests/Ringtone6.Checks -c Release -- "C:\Games\Grand Theft Auto VI\game"
```

| Check | What it protects |
| --- | --- |
| A short WAV fills the slot with exact stock-sized packets | 44.1 kHz mono is resampled and converted to stereo. All 984 packets are 320 bytes with header `0xFC`, and they decode to audible sound. |
| A long WAV is trimmed to the stock length with a fade-out | Long audio stops at 942,545 frames and fades to silence. |
| A 48 kHz stereo float WAV keeps its length and level | The no-resampling path and float-to-16-bit conversion |
| A file that is not audio is rejected | Text files named `.mp3` or `.wav`, and unsupported extensions, give a user-facing error. |
| A locked archive is left unchanged | An open archive is reported as "Close the game…" and nothing is written. |
| An unrecognized bank is left unchanged | Ringtone6 refuses to overwrite a bank it doesn't recognize. |
| A recognized bank is replaced in place | Only the bank's bytes change. The bytes around it are kept. |
| The live stock bank accepts a replacement that only changes the ringtone | Runs only with a game folder. It confirms the stock hash and builds and validates a real replacement bank. |

The checks generate their own WAV files and use small temporary files instead of a real archive, so they run anywhere, including CI. Add a check when you fix a bug or add behavior that can be tested without game files.

## Continuous integration

| Workflow | Runs on | Does |
| --- | --- | --- |
| `.github/workflows/build.yml` | Pushes to `main`, pull requests, manual runs | Formatting, build, checks, publish, and uploads the app as the `Ringtone6-win-x64` artifact for 14 days |
| `.github/workflows/release.yml` | Tags starting with `v` | Checks the tag against the project version, then builds, runs the checks, zips the app, and creates a GitHub release with generated notes |

Dependabot opens monthly pull requests for NuGet packages and GitHub Actions.

CI has no game files, so the game-folder check and in-game testing are manual. Pull requests that change audio conversion, the sound bank, or installation should say which of them were run.

## In-game checklist

Use this list for changes that affect what plays in game, and before every release. Close the game before each change in Ringtone6.

**Normal mode**

1. Choose an audio file. Start the game with your regular LarpCity launcher. Preview the ringtone in the phone's settings, then let an incoming call ring. You should hear your file.
2. Choose a second file and repeat. You should hear the second file.
3. Open the file picker and cancel it. Then choose a file that isn't audio, such as a text file renamed to `.mp3`. The status line should show an error, and the second file should still play in game.
4. Click **Restore stock**. The stock ringtone should play. Optionally, confirm that `Get-FileHash audio.rpf` matches the hash you recorded before testing.
5. Check that other game audio, such as music and dialogue, still plays normally.

**Safe mode**

1. Turn on **Safe mode** and choose a file. On a first run, the status line shows the copy progress.
2. Start the game with **Show launcher** → `series-x.cmd`. You should hear your file on a preview and an incoming call.
3. Start the game with your regular LarpCity launcher. The installed game's ringtone should be unchanged.
4. Repeat steps 2 to 4 from the Normal mode list using the safe launcher.

In your pull request or release notes, record the game build, the LarpCity version from `BUILD.txt`, and the mode you tested.

## Releasing

1. Set `<Version>` in `Directory.Build.props`, for example `0.2.0`.
2. Run the in-game checklist with a build of that commit.
3. Commit, then tag the commit with the same version and push the tag:

   ```powershell
   git tag v0.2.0
   git push origin v0.2.0
   ```

4. The release workflow fails if the tag doesn't match `<Version>`. Otherwise it publishes `Ringtone6-win-x64.zip` to a new GitHub release.
