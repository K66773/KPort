<p align="center"><img src="docs/media/kport-banner.svg" alt="KPort — Windows / NVIDIA compatibility runtime" width="900"></p>

<p align="center">
  <a href="https://github.com/K66773/KPort/releases/tag/v0.1.0-preview.1">Download preview</a> ·
  <a href="docs/QUICKSTART.md">Getting started</a> ·
  <a href="docs/BUILD.md">Build from source</a> ·
  <a href="DEVLOG.md">Development diary</a> ·
  <a href="https://github.com/K66773/KPort/issues">Report a problem</a>
</p>

<p align="center">
  <img alt="Platform" src="https://img.shields.io/badge/Windows_11-x64-2563eb">
  <img alt="GPU" src="https://img.shields.io/badge/NVIDIA-D3D12-76b900">
  <img alt="Status" src="https://img.shields.io/badge/status-experimental_preview-f59e0b">
  <a href="LICENSE"><img alt="License" src="https://img.shields.io/badge/runtime-GPL--3.0--or--later-64748b"></a>
</p>

KPort is an experimental Windows compatibility runtime for Xbox Series graphics on NVIDIA. I'm **66773**. I maintain this fork, its downloadable preview and the measurements published here.

The loader and system API layer run the console executable; `victory_gpu` translates graphics calls to D3D12, and the shader translator converts console GFX10 programs to DXIL. This repository includes runtime source, launcher, configuration, build instructions and test records.

## Download and run

**[Download KPort for Windows x64](https://github.com/K66773/KPort/releases/download/v0.1.0-preview.1/KPort-v0.1.0-preview.1-windows-x64.zip)** · [Release notes and checksums](https://github.com/K66773/KPort/releases/tag/v0.1.0-preview.1)

1. Extract the ZIP to a folder you can write to.
2. Double-click **KPort.cmd** and select your own `game_scarlett_master.exe`.
3. Let the first launch prepare shaders. Later launches reuse the cache.

The package includes the runtime, launcher, 1080p settings and notices. Supply your own game files. No installer or administrator access is needed. See [Getting started](docs/QUICKSTART.md) for cache locations, controller use and launching a source build.

**This is a test release. Stable 30 FPS and correct graphics throughout the story have not been achieved.** Faces, hair, lighting and water still have visible defects; movement can stutter and some attempts have crashed. [Known issues](docs/KNOWN_ISSUES.md)

## See it running

https://github.com/user-attachments/assets/055c94f0-8779-4e50-af19-b6644177e4ec

This 25-second recording shows **v0.1.0-preview.1**, the downloadable preview. It is my own real-time gameplay capture, without motion interpolation or speed changes. The scene renders at 1920 × 1080; the captured window client is 1818 × 992. The video frame rate is not a claim about rendered game FPS. [Recording details](measurements/2026-11-28-preview-release.json) · [Download the video](https://github.com/K66773/KPort/releases/download/v0.1.0-preview.1/KPort-prison-preview.mp4)

## Latest validation results

My latest complete 70-second walking tests measured **28.54 FPS** at **1280 × 720 internal / 3840 × 2160 output**, and **26.69 FPS** at **1280 × 720 internal / 1920 × 1080 output**. The 1080p output dimensions were checked against the actual backbuffer and all seven captured images. This is **not native 1080p rendering**. Both tests used full copy-back and no DLSS, frame generation or ray tracing.

| Validation build | Average FPS | p95 frame time | Longest frame |
| --- | ---: | ---: | ---: |
| `f37a9297`, 720p → 4K | 28.54 | 50.41 ms | 527.65 ms |
| `ddb5d446`, 720p → 1080p | 26.69 | 64.75 ms | 665.78 ms |

Camera and NPC state differ, so the results do not establish a causal speedup. **Neither test achieved stable 30 FPS.** White facial streaks remain visible in the output-size test; part of the indirect lighting is still replaced. These builds have not replaced the download. [Measurements and qualifications](measurements/2026-11-28-full-copyback-output.json)

**The downloadable preview remains `225d1586`, version v0.1.0-preview.1.** Validation targets remain correct graphics and stable 30 FPS at 720p, followed by native 1080p with the same texture quality, then ray tracing. Changes must preserve rendering quality, frame delivery and stability.

## Measured progress

My test PC: **RTX 5070 Ti 16 GB · Core Ultra 7 265K · 32 GB RAM · Windows 11 Pro**. These results count distinct successful DXGI presents, without DLSS, frame generation or ray tracing.

| Test | Render resolution | Duration | Measured FPS | What it establishes |
| --- | --- | ---: | ---: | --- |
| Best earlier prison walk | 1280 × 720, composed to 4K | 70 s | **29.20** | Best short result; older executable |
| Earlier endurance walk | 1280 × 720, composed to 4K | 250 s | **28.25** | 10-second windows varied from 20.3 to 30.2 FPS |
| Current preview, Present option off | 1920 × 1080 | 70 s | **18.40** | Complete measured route; substantial stalls remain |
| Current preview, Present option on | 1920 × 1080 | 70 s | **22.29** | Complete measured route; still not stable 30 FPS |

**Graphics qualification:** these fast profiles replace part of the game's indirect lighting. “Native 1080p” describes render resolution, not complete original lighting or verified shader correctness. The older 18.06 FPS profile also skipped pipelines and is not a complete-graphics baseline. [Audited settings](measurements/2026-11-28-lighting-qualification.json)

The two current-preview cases used the same executable but differed in camera/NPC state, caches, workload and background activity. Their difference is not an isolated causal FPS gain. A short average does not establish sustained performance. [Current-preview measurements](measurements/2026-11-28-present-preview.json) · [Endurance data](measurements/2026-11-27-endurance.json)

## Source and development

KPort builds on [VI-BR-PORT](https://github.com/edsuuu/VI-BR-PORT), extending [Marvisak's VIctory](https://github.com/Marvisak/VIctory). My work focuses on shader correctness, resource ownership, CPU/GPU transfers, synchronization and measuring real frame delivery. [Credits and provenance](docs/CREDITS.md) · [Upstream README](UPSTREAM.md)

The preview uses tested renderer snapshot `225d1586`. A separate Neptune shader experiment passes useful compatibility checks but is **not included in this download**. [Research results](measurements/2026-11-28-neptune-shader-research.json)

My next target is sustained 30 FPS with correct graphics, before adding ray tracing. I keep the [dated diary](DEVLOG.md) and [measurement records](measurements/) alongside the code. Later-scene loading has been observed, but story-wide completion and performance have not been verified.

## Contribute

See [BUILD.md](docs/BUILD.md) and [CONTRIBUTING.md](CONTRIBUTING.md). For bugs, include the release, GPU/driver, CPU, RAM, scene and whether the issue repeats after shaders have warmed. Keep game files and extracted data out of issues and pull requests.

The runtime is **GPL-3.0-or-later**. Preserve the [license](LICENSE), source and attribution when redistributing it. The upstream format-table exception is documented in [the asset policy](docs/asset-policy.md). KPort is not affiliated with the game's developer or publisher.
