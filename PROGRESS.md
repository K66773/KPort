# KPort progress report

Updated 28 November 2026. This report describes measured capabilities and remaining work. All results are self-reported on the test hardware below; no independent verification is claimed.

## Status

| Area | Status | Evidence and remaining work |
| --- | --- | --- |
| Windows/NVIDIA startup | OK in measured runs | Executable loads, graphics device starts and the opening 3D scene renders |
| Input and traversal | Partial | Prison traversal and ordinary boat controls observed; complete mission compatibility unverified |
| Later checkpoint loading | OK for the tested checkpoint | Fresh launch reproduced the boat conversation and subsequent control view |
| Textures and shaders | Partial | Faces, colored skin tiles, water and lighting still have visible defects; original indirect lighting is partly replaced |
| 720p frame delivery | Partial | Candidate: 29.50 FPS over 70 seconds, p95 38.9 ms, longest frame 138.9 ms |
| Native 1080p | Partial | Downloadable preview measured 22.29 FPS over 70 seconds; stable 30 FPS unverified |
| Long story stability | Partial | Bounded 20-minute world observation ended as planned; full mission and whole-story completion unverified |
| GPU ray tracing | Pending | Performance testing remains non-RT until correct graphics and stable 30 FPS are established |

## Latest performance comparison

Both prison tests use the Series S profile at 1280 × 720 internally, composed to 3840 × 2160, with full copy-back. Captures are outside the measured window. DLSS, frame generation and ray tracing are off; no process RAM cap is imposed.

| Validation | Successful visible presents | Measured time | Average | p95 / p99 | Longest | Frames above 150 ms |
| --- | ---: | ---: | ---: | --- | ---: | ---: |
| Resource-description padding candidate | 2,065 | 70 s | 29.50 FPS | 38.9 / 60.9 ms | 138.9 ms | 0 |
| Fresh unchanged-renderer control | 1,906 | 70 s | 27.23 FPS | 53.6 / 107.6 ms | 601.4 ms | 13 |

The candidate is promising but not promoted. The two runs differ visibly in camera, lighting and NPC state, so they do not isolate a reproducible causal speedup. Facial defects remain in the reviewed images. A high average and no frame above 150 ms do not prove stable 30 FPS. [Full run records](measurements/2026-11-28-resource-padding-comparison.json)

## Story coverage

A bounded observation reached the prison, common room, corridor, interview room, store/escape tutorials, Chapter I coastal scenes and the boat sequence. It ended at its planned stop without an unexpected crash. All 199 original captures were reviewed. Periodic captures and mixed gameplay/cinematics make this coverage evidence rather than a clean FPS benchmark.

The saved later checkpoint was then reloaded successfully. A capture-free, input-free 75-second boat cinematic window delivered 2,080 accepted visible presents: 27.73 FPS, p95 58.6 ms, p99 109.9 ms and a longest frame of 362.8 ms. Normal boat control was subsequently observed. This does not prove a completed mission or sustained performance across the story. [Coverage and reload evidence](measurements/2026-11-28-story-coverage-and-boat-reload.json)

## Hardware and release scope

RTX 5070 Ti 16 GB, Core Ultra 7 265K, 32 GB system RAM, Windows 11 Pro. This is a shared PC; background activity and cache state can affect comparisons. The long observation reached 21.3 GiB resident memory and about 704 MiB system-available RAM at its lowest; this does not establish a memory leak.

The public download remains v0.1.0-preview.1, runtime `225d1586`, with corresponding source and notices. Newer validation executables and their results are identified separately and have not replaced that release. The embedded seven-second gameplay excerpt shows the newer `aa89da26` validation build at internal 720p. The earlier native-1080p preview.1 recording remains available with the release. Neither video is an FPS benchmark.

## Next milestones

1. Correct remaining native texture and shader defects without startup, graphics, memory or pacing regressions.
2. Reproduce stable 30 FPS at 720p over longer, varied gameplay; then reproduce native 1080p with the same texture quality.
3. Enable GPU ray tracing only after stable non-RT performance, and verify its graphics and frame-time cost separately.

[Download](https://github.com/K66773/KPort/releases/tag/v0.1.0-preview.1) · [Known issues](docs/KNOWN_ISSUES.md) · [Validation history](DEVLOG.md) · [Measurement records](measurements/)
