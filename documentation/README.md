# Ringtone6 documentation

These pages explain how Ringtone6 works, for anyone who wants to understand it, fix something, or extend it. For installing and using the app, start with the [main README](../README.md).

| Page | Read it when |
| --- | --- |
| [How Ringtone6 works](how-it-works.md) | You're new to the code. It covers the apply flow, the components, and the safety rules every change must keep. |
| [Ringtone format](ringtone-format.md) | You're touching audio conversion or the sound bank, or you want to know why in-place replacement is safe. |
| [Install modes](install-modes.md) | You're changing what Normal or Safe mode writes, restoring, or the settings file. |
| [Building and testing](building-and-testing.md) | You want to build, run checks, test in game, or publish a release. |
| [Supporting a game build](supporting-a-game-build.md) | A GTA VI update changed `audio.rpf` and Ringtone6 reports an unsupported build. |

## Glossary

| Term | Meaning |
| --- | --- |
| `audio.rpf` | The game's 26.6 GB audio archive in the GTA VI `game` folder |
| RPF9 | The archive format used by GTA VI. Archives can be nested inside other archives. |
| AWC | Audio Wave Container, the game's sound bank format |
| Sound bank | `cell_ringtone_synth_arp.awc`, the AWC file that holds the default ringtone |
| Stream | One sound inside an AWC. The default ringtone is stream `1d2445eb`. |
| Packet | One 20 ms Opus frame. The ringtone is 984 packets of 320 bytes. |
| LarpCity | The runner that starts the game on Windows. Ringtone6 reads its `game-dir.txt` to find the game. |
| Installed game | The GTA VI folder LarpCity points to. Normal mode writes here. |
| Safe copy | Ringtone6's separate game folder in `%LOCALAPPDATA%\Ringtone6\game`. Safe mode writes here. |
