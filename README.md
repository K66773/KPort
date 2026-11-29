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

**KPort is a portable Windows / NVIDIA runtime for an Xbox Series build you already have.** It is free. The source is in this repository. Maintained by **66773**.

KPort is released under **GNU GPL-3.0-or-later**. The license text is [LICENSE](LICENSE). The graphics runtime uses the same license, so the portable package does too. Third-party pieces shipped beside it keep their own terms, listed in the package as `licenses/KOMPONENTEN.txt`.

The loader runs that executable on the host CPU. `victory_gpu` translates graphics calls to Direct3D 12. The shader translator converts GFX10 programs to DXIL. You supply the game files. This repository does not.

## Setup

[PROMPT.md](PROMPT.md)

1. Download [KPort 0.3.0 portable](https://github.com/K66773/KPort/releases/tag/v0.3.0-portable).
2. Extract the ZIP and start `KPort.exe`.
3. Point it at your own `game_scarlett_master.exe` (build 1.0.2.1) if the search does not find it.
4. Choose **Einrichten und spielen**. Shader translation runs on that PC, then the game starts.

No separate installer and no administrator account. The default folder is `%LOCALAPPDATA%\Programs\KPort`. [Install](docs/INSTALL.md) · [Settings and experimental MFG](docs/EINSTELLUNGEN.md) · [Older command-line notes](docs/QUICKSTART.md)

The earlier preview remains at [v0.1.0-preview.1](https://github.com/K66773/KPort/releases/tag/v0.1.0-preview.1). Laboratory notes stay in [PROGRESS.md](PROGRESS.md). They are not a product claim.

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
