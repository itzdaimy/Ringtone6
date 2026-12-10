# Contributing to Ringtone6

Thanks for helping out. Ringtone6 is deliberately small: one window that sets the default ringtone safely. Changes that keep it simple and safe are the easiest to accept.

## Report a bug

Open a [GitHub issue](https://github.com/itzdaimy/Ringtone6/issues/new/choose) and include:

- The Ringtone6 version or commit, and your Windows version
- Your GTA VI build and LarpCity version (the first line of LarpCity's `BUILD.txt`)
- The mode you used, Normal or Safe
- The exact status message and the steps that reproduce it
- For audio problems: the file type, length, sample rate, and channel count. Attach the file only if you have the rights to share it.

Keep game archives, executables, extracted game audio, saves, and personal paths out of issues and pull requests. For security problems, follow [SECURITY.md](SECURITY.md) instead.

## Make a change

1. Read [How Ringtone6 works](documentation/how-it-works.md) and the page for the area you're changing in [documentation](documentation/README.md).
2. Build and run the checks:

   ```powershell
   .\build.bat
   ```

   If your change touches the sound bank, the installer, or audio conversion, also run the checks against your own game folder. They only read it.

   ```powershell
   .\build.bat "C:\Games\Grand Theft Auto VI\game"
   ```

3. If your change affects what plays in game, follow the [in-game checklist](documentation/building-and-testing.md#in-game-checklist). Say in your pull request which steps you ran and in which mode.
4. Open a pull request against `main`. CI must pass.

## Code guidelines

- Use descriptive names and keep source files free of comments. The code and the documentation should explain themselves.
- Keep checks focused on meaningful behavior. Add one to `tests/Ringtone6.Checks` when you fix a bug or add behavior that can be tested without game files.
- Treat audio files, archive contents, paths, and metadata as untrusted input. Never modify the user's chosen audio file.
- Prepare and validate everything before writing to an archive. Any failure must leave the current ringtone in place.
- Show problems to the user in plain language that says what to do next. Throw `RingtoneException` for messages meant for the status line.
- Keep formatting consistent with `.editorconfig`. Running `dotnet format Ringtone6.slnx` fixes most issues, and CI runs it with `--verify-no-changes`.
- Update the documentation in `documentation/` and the README when behavior, file locations, or messages change.

## Project layout

| Path | Purpose |
| --- | --- |
| `src/Ringtone6.App/` | WPF window and user interaction |
| `src/Ringtone6.Core/Audio/` | Decoding, Opus encoding, and sound bank layout |
| `src/Ringtone6.Core/Game/` | Supported game build values and LarpCity discovery |
| `src/Ringtone6.Core/Install/` | Normal and Safe mode installation, restore, and settings |
| `tests/Ringtone6.Checks/` | Behavior checks run by `build.bat` and CI |
| `documentation/` | Contributor documentation |
| `.github/workflows/` | Build and release workflows |
