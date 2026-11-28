<p align="center"><img src="docs/media/kport-banner.svg" alt="KPort - Windows / NVIDIA compatibility runtime" width="900"></p>

<p align="center">
  <a href="https://github.com/K66773/KPort/releases/tag/v0.1.0-preview.1">Download preview</a> ·
  <a href="docs/QUICKSTART.md">Getting started</a> ·
  <a href="PROGRESS.md">Progress report</a> ·
  <a href="docs/BUILD.md">Build from source</a> ·
  <a href="https://github.com/K66773/KPort/issues">Report a problem</a>
</p>

<p align="center">
  <img alt="Platform" src="https://img.shields.io/badge/Windows_11-x64-2563eb">
  <img alt="GPU" src="https://img.shields.io/badge/NVIDIA-D3D12-76b900">
  <img alt="Status" src="https://img.shields.io/badge/status-experimental_preview-f59e0b">
  <a href="LICENSE"><img alt="License" src="https://img.shields.io/badge/runtime-GPL--3.0--or--later-64748b"></a>
</p>

**KPort is an experimental Xbox Series compatibility runtime for Windows and NVIDIA, currently tested with Grand Theft Auto VI (GTA VI).** Maintained by **66773**.

The loader runs the console executable on the host CPU and supplies the system APIs it calls. The `victory_gpu` backend translates graphics calls to Direct3D 12, while the shader translator converts console GFX10 programs to DXIL. Source, launcher, configuration, preview downloads and measured validation results are available here.

## Current capabilities

| Capability | Verified scope |
| --- | --- |
| Start and enter the 3D world | Opening prison scene on the NVIDIA test PC |
| Move and interact | Opening traversal; later validation reaches normal boat controls |
| Reload a later story checkpoint | Boat conversation and subsequent gameplay reproduced after a fresh launch |
| Native 1080p rendering | Downloadable preview: 22.29 FPS in one complete 70-second walk |
| Near-30 FPS at internal 720p | Unreleased candidate: 29.50 FPS over 70 seconds; stutter remains |

**Stable 30 FPS, complete story compatibility and correct graphics throughout the game are not yet verified.** Facial patches, colored skin tiles, lighting errors and pale/white water remain. The fast profiles replace part of the original indirect lighting. [Progress report](PROGRESS.md) · [Known issues](docs/KNOWN_ISSUES.md)

## Download and run

**[Download KPort for Windows x64](https://github.com/K66773/KPort/releases/download/v0.1.0-preview.1/KPort-v0.1.0-preview.1-windows-x64.zip)** · [Release notes and checksums](https://github.com/K66773/KPort/releases/tag/v0.1.0-preview.1)

1. Extract the ZIP to a folder you can write to.
2. Double-click **KPort.cmd** and select your own `game_scarlett_master.exe`.
3. Let the first launch prepare shaders. Later launches reuse the cache.

The package includes the runtime, launcher, 1080p settings and notices. Supply your own game files. No installer or administrator access is needed. See [Getting started](docs/QUICKSTART.md) for cache locations and controller use.

The download remains **v0.1.0-preview.1**, runtime **`225d1586`**. The newer 29.50 FPS validation candidate is not included in that release.

## See it running

https://github.com/user-attachments/assets/a71b87ea-b1f7-4b29-bbc2-a5176c52328b

A selected seven-second continuous boat ride from **unreleased validation build `aa89da26`**, at **1280 x 720 internal rendering / 3840 x 2160 composite**. Only the 1818 x 992 KPort window is recorded. The excerpt preserves original timing, without interpolation or speed changes. White water and other graphics defects remain. **The recording is not an FPS benchmark**, and it is not the downloadable preview. [Capture details](measurements/2026-11-28-boat-gameplay-media.json) · [Earlier native-1080p preview.1 recording](https://github.com/K66773/KPort/releases/download/v0.1.0-preview.1/KPort-prison-preview.mp4)

## Measured performance

Test PC: **RTX 5070 Ti 16 GB · Core Ultra 7 265K · 32 GB RAM · Windows 11 Pro**. Listed measurements use no DLSS, frame generation, ray tracing or process RAM cap.

| Build and scene | Internal / output | Duration | Average FPS | p95 | Longest frame |
| --- | --- | ---: | ---: | ---: | ---: |
| Resource-description candidate, prison walk | 720p / 4K | 70 s | **29.50** | 38.9 ms | 138.9 ms |
| Fresh unchanged-renderer control, prison walk | 720p / 4K | 70 s | **27.23** | 53.6 ms | 601.4 ms |
| Later-checkpoint validation, boat cinematic | 720p / 4K | 75 s | **27.73** | 58.6 ms | 362.8 ms |
| Downloadable preview, Present option on | Native 1080p internally | 70 s | **22.29** | 80.6 ms | 1,446.3 ms |

The candidate had no frame above 150 ms in its measured window. **This does not establish stable 30 FPS.** Camera, lighting and NPC state differ visibly from the fresh control, so a reproducible causal gain is not yet verified. All seven views from each prison run were reviewed; facial defects remain. The 720p scene composed to 4K is not native 4K rendering.

[Candidate/control records](measurements/2026-11-28-resource-padding-comparison.json) · [Boat and story coverage](measurements/2026-11-28-story-coverage-and-boat-reload.json) · [Preview measurements](measurements/2026-11-28-present-preview.json) · [Lighting qualification](measurements/2026-11-28-lighting-qualification.json)

## Development priorities

1. Correct faces and native textures/shaders, preserving startup and rendering quality; stabilize 30 FPS at 720p.
2. Preserve that quality and stabilize 30 FPS at native 1080p.
3. Enable and verify GPU ray tracing after the non-RT target is stable.

A bounded 20-minute observation reached later story scenes without an unexpected crash, and the boat checkpoint can be reloaded. A completed mission, whole-story compatibility and sustained 30 FPS remain unverified. [Current progress](PROGRESS.md) · [Validation history](DEVLOG.md) · [Measurements](measurements/)

## Source and credits

KPort builds on [VI-BR-PORT](https://github.com/edsuuu/VI-BR-PORT), extending [Marvisak's VIctory](https://github.com/Marvisak/VIctory). Work focuses on shader correctness, resource ownership, CPU/GPU transfers, synchronization and actual frame delivery. [Build instructions](docs/BUILD.md) · [Contributing](CONTRIBUTING.md) · [Credits and provenance](docs/CREDITS.md) · [Upstream README](UPSTREAM.md)

The runtime is **GPL-3.0-or-later**. Preserve the [license](LICENSE), corresponding source and attribution when redistributing it. The format-table exception is documented in the [asset policy](docs/asset-policy.md). Game files and extracted assets are not distributed. KPort is not affiliated with the game's developer or publisher.
