# KPort measurement guide

I am 66773. My local test PC is an **RTX 5070 Ti 16 GB, Core Ultra 7 265K, 32 GB RAM, Windows 11 Pro**. Results on other hardware are identified separately.

I count distinct successful DXGI presents across the complete declared wall-clock window. New visibility-aware controls also reject minimized or hidden presentation. Capture rate, menu FPS and frame-generation output are not rendered game FPS. Photo captures are outside the measured 70-second walking interval; a visual-only run is not an FPS benchmark.

Each record identifies source/binary hashes, internal render resolution, composed output, settings, capture scope and limitations. Camera/NPC state and caches can differ even with the same scripted inputs. A single whole-run difference does not establish a causal improvement. A short average near 30 does not establish stable 30 FPS or story-wide correctness.

- [Recovered 720p reference and exact historical repeat](../measurements/2026-11-28-recovered-baseline.json)
- [Published preview native-1080p controls](../measurements/2026-11-28-present-preview.json)
- [Lighting qualification](../measurements/2026-11-28-lighting-qualification.json)
- [Earlier endurance data](../measurements/2026-11-27-endurance.json)

The fast profiles replace indirect lighting; “native 1080p” describes resolution, not verified all-original graphics. DLSS, frame generation and actual ray tracing are off in these controls. The stage order is clean faces and stable 30 FPS at 720p, then native 1080p at the same texture quality and stable 30 FPS, then ray tracing.

The previously copied RTX 4060 Ti / 64 GB report is retained as [historical upstream measurements](UPSTREAM_BENCHMARKS.md). It must not be presented as my KPort machine or my reproduced results.
