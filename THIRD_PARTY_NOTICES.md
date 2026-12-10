# Third-party notices

The [MIT license](LICENSE) covers Ringtone6's original code. The components below keep their own licenses and copyright notices.

| Component | Use | License and notices |
| --- | --- | --- |
| [Concentus 2.2.2](https://www.nuget.org/packages/Concentus/2.2.2) | Opus encoding of the ringtone and decoding during validation | [BSD license and Opus notice](licenses/CONCENTUS-LICENSE.txt) |
| [NAudio.Core and NAudio.Wasapi 3.3.0](https://github.com/naudio/NAudio) | WAV reading, resampling, channel mapping, and MP3 decoding through Windows Media Foundation | [MIT, Mark Heath](licenses/NAUDIO-LICENSE.txt) |
| [System.Numerics.Tensors](https://github.com/dotnet/runtime) | Dependency of Concentus | MIT, .NET Foundation and contributors |

`src/Ringtone6.Core/Ringtone6.Core.csproj` lists the direct NuGet references. NuGet records the resolved packages in each project's `obj/project.assets.json`. The published app includes this file and the `licenses` folder. Include them when you redistribute binaries.

## Game data and other tools

- Grand Theft Auto VI archives and executables are game data the user supplies. They are not covered by Ringtone6's license, and Ringtone6 does not distribute them.
- LarpCity is a separate project with its own license. Ringtone6 does not include it. In Safe mode, Ringtone6 copies launcher files from the user's own LarpCity installation into a local folder on the same computer.
- MP3 decoding uses Windows Media Foundation, which is part of Windows.
