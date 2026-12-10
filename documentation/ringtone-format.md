# Ringtone format

This page describes where the default ringtone lives in GTA VI build 1.0.2.1, how its sound bank is laid out, and how Ringtone6 encodes audio to fit it. The values come from `src/Ringtone6.Core/Game/SupportedBuild.cs` and `RingtoneFormat.cs`.

## Location

| Item | Value |
| --- | --- |
| Archive | `audio.rpf`, 28,543,454,672 bytes |
| Nested archive | `sfx/core.streams.rpf`, at offset 28,184,424,448 in `audio.rpf`. It starts with the RPF9 magic `9FPR`. |
| Sound bank | `cell_ringtone_synth_arp.awc`, at offset 6,811,648 in the nested archive (28,191,236,096 in `audio.rpf`) |
| Bank size | 555,136 bytes, stored uncompressed and unencrypted |
| Stock bank SHA-256 | `5F354CA01F42F13626EF3F0589CF6A12CC74D81B132DC5D039BE33A2498509E0` |
| Default ringtone stream | `1d2445eb` |
| Other stream in the bank | `119d5e75`. Ringtone6 leaves it byte-for-byte unchanged. |

Because the bank is stored uncompressed at a fixed position, Ringtone6 can read and write it directly with plain file offsets. It doesn't need to parse or rebuild the archive.

## Sound bank layout

The bank is an AWC file beginning with `ADAT`. Ringtone6 reads only the fields it needs and checks each one, failing if anything is unexpected:

| Offset in bank | Field | Stock value |
| --- | --- | --- |
| 86 | Block size | 524,288 |
| 90 | Channel (stream) count | 2 |
| 94 | First stream ID | `119d5e75` |
| 110 | Second stream ID (16-byte stride) | `1d2445eb` |
| 128 | Start of the first data block | |

Audio data is split into blocks of up to 524,288 bytes. This bank has two: one at offset 128 and a 30,720-byte final block. Each block starts with a table:

- 24 bytes per stream. The second 32-bit value of each entry is the number of 2,048-byte pages that stream has in this block.
- 4 bytes per page.
- Padding to the next 2,048-byte boundary.

The pages follow: first all of the `119d5e75` pages, then all of the `1d2445eb` pages. The ringtone has 155 pages in the first block and 9 in the second.

Each ringtone page holds six packets. Each packet is a 16-bit little-endian length (always 320) followed by the packet bytes. A 16-bit zero ends the page, and the rest of the page is padding.

```text
page (2,048 bytes)
├─ 0x0140 │ 320 bytes of Opus   ← packet 1
├─ 0x0140 │ 320 bytes of Opus   ← packet 2
│  … six packets in total …
├─ 0x0000                       ← end of page
└─ padding
```

That gives 164 pages × 6 = **984 packets**. `RingtoneBank.FindRingtonePackets` walks this structure and returns the offset of each packet's first byte. It throws if a length isn't 320, a page lacks its terminator, a page crosses its block, or the total isn't 984.

## Audio format

| Property | Value |
| --- | --- |
| Codec | Opus, CELT-only mode |
| Packet header (TOC) | `0xFC`: configuration 31 (CELT, full band, 20 ms), stereo, one frame per packet |
| Sample rate and channels | 48 kHz, stereo |
| Frame size | 960 samples per channel (20 ms) |
| Bitrate | 128 kbps constant, which gives exactly 320 bytes per packet |
| Length | 984 packets = 944,640 frames. The game plays 942,545 frames, about 19.64 s. |

Ringtone6 configures Concentus to match: application `AUDIO`, `UseVBR = false`, forced CELT-only mode, full bandwidth, complexity 10, and bitrate 128,000. Hard CBR makes every packet exactly 320 bytes, and the encoder checks each packet's size and header byte. Concentus runs in managed mode, without a native `libopus`, so output is the same on every machine.

The encoder's 312-sample lookahead delays the audio by 6.5 ms. That is inaudible on a ringtone, so it isn't compensated.

## Why in-place replacement is safe

Every new packet is exactly as long as the one it replaces, so:

- The bank stays 555,136 bytes, and no other bytes in it move. The page tables, block headers, and the other stream stay identical.
- The archive's table of contents, entry sizes, and offsets don't change.
- Only the 984 × 320 = 314,880 bytes of ringtone payload differ from stock.

`RingtoneBank.MatchesOutsideRingtone` checks exactly this before anything is written, and the installer uses it to recognize a bank it wrote earlier. The archive is not re-signed. Playback through LarpCity was proven on the supported build in both the in-game ringtone preview and an incoming call.

## Inspecting a bank

[RPFViewer](https://github.com/itzdaimy/RPFViewer-VI) can open `audio.rpf`, browse to `sfx/core.streams.rpf/cell_ringtone_synth_arp.awc`, play both streams, and export them as WAV. This is the quickest way to listen to a bank Ringtone6 produced, or to explore a new game build.
