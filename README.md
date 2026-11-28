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

[![KPort prison-scene preview](https://github.com/K66773/KPort/releases/download/v0.1.0-preview.1/KPort-prison-preview.jpg)](https://github.com/K66773/KPort/releases/download/v0.1.0-preview.1/KPort-prison-preview.mp4)

[Watch / download the gameplay recording](https://github.com/K66773/KPort/releases/download/v0.1.0-preview.1/KPort-prison-preview.mp4). This is my own captured test footage. The recording's video frame rate is not a claim about rendered game FPS; recording also adds overhead.

## Current local recovery

I have rebuilt my earlier graphics snapshot with the newer KPort title-bar telemetry. The shader compiler, texture decoder and rendering implementation remain those of `35f6be1`; the local frontend is `4dae0465`. The new telemetry and real NVIDIA minimize/restore accounting test pass. **This local binary is not in the download above yet; the published preview remains `225d1586`.**

The recovered renderer completed two capture-free 70-second walks at **26.93 and 26.96 FPS**, internally **1280 × 720**, composed to **3840 × 2160**. These are not native-1080p measurements. A fully unchanged repeat of the archived 29.20-FPS executable and settings returned **24.60 FPS**. Camera and lighting differ between attempts, so I claim no causal speedup. Faces remain faulty; occasional colored face/arm tiles and some lighting artifacts remain reported. [Detailed controls](measurements/2026-11-28-recovered-baseline.json)

My order is now **clean faces and stable 30 FPS at 720p → native 1080p with the same texture quality and stable 30 FPS → ray tracing**. I am testing individual changes against the recovered renderer. A face improvement is not accepted if other graphics, frame delivery, startup, stability or memory behavior regress. Incomplete comparisons stay isolated. [Change acceptance rule](docs/REGRESSION_POLICY.md)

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
