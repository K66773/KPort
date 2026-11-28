# Run KPort

Download the Windows x64 ZIP from [Releases](https://github.com/K66773/KPort/releases/tag/v0.1.0-preview.1), extract it, then double-click **KPort.cmd**. Choose your own `game_scarlett_master.exe`. Keep its original files and folder structure together.

The preview is tested on Windows 11 with an RTX 5070 Ti 16 GB and 32 GB system RAM. Minimum requirements have not been established. It uses D3D12 and the native 1080p Series X path. DLSS, frame generation and ray tracing are off; indirect light is a replacement pass. [Known issues](KNOWN_ISSUES.md)

The binary also needs the Microsoft Visual C++ v14 x64 runtime. If it is not installed, use Microsoft's [official Redistributable download](https://learn.microsoft.com/en-us/cpp/windows/latest-supported-vc-redist). The KPort ZIP does not bundle that installer.

The first launch prepares shaders and may take several minutes. Subsequent launches reuse the cache. A controller is supported through the runtime's XInput path. The launcher does not inject benchmark inputs or a camera route.

## Cache, saves and logs

Defaults are under `%LOCALAPPDATA%\KPort`: `cache`, `userdata` and `logs`. They are outside the source tree. The launcher does not apply a process RAM cap.

To choose another cache drive:

```powershell
.\KPort.ps1 -GameExe 'D:\MyGame\game_scarlett_master.exe' -CacheDir 'G:\KPort\cache'
```

For separate user data or no file picker:

```powershell
.\KPort.ps1 -GameExe 'D:\MyGame\game_scarlett_master.exe' -DataDir 'G:\KPort\userdata' -NoDialog
```

Keep the `userdata` folder when updating and back it up before changing builds. The launcher prints the run-log location at startup.

## Source checkout

Follow [BUILD.md](BUILD.md), then run:

```powershell
.\KPort.ps1 -Runtime '.\target\diag\victory.exe' -GameExe 'D:\MyGame\game_scarlett_master.exe'
```

`KPort.exe --help` shows the runtime's advanced CLI. Internal crate and command names retain the upstream `victory` name.
