# KPort

I'm **66773**, and I'm developing KPort, an experimental Windows compatibility layer for Xbox Series graphics on NVIDIA. This repository is my development diary and benchmark record.

My local build uses [VI-BR-PORT at 94e5841](https://github.com/edsuuu/VI-BR-PORT/tree/94e5841537daed4596fa7126cbda714fe550925b), which extends [Marvisak's VIctory](https://github.com/Marvisak/VIctory). I keep the Rust loader and system API layer, use `victory_gpu` to map the console's graphics calls to Windows D3D12, and use the VIctory shader translator for GFX10 to DXIL. My changes focus on NVIDIA shader execution, resource and descriptor lifetimes, memory transfers, and measuring real frame delivery.

**Graphics qualification (28 November):** My measured fast profiles replace part of the title's indirect lighting. Earlier references to native 1080p describe the render resolution, not complete original lighting or verified shader correctness. The older 18.06 FPS profile also explicitly skipped pipelines. None of these results proves sustained 30 FPS with correct native graphics. [Profile audit](measurements/2026-11-28-lighting-qualification.json)

My best observed result with replacement indirect lighting is **29.2 FPS over 70 seconds of scripted movement in the opening prison scene**. I counted 2,044 distinct successful DXGI presents. The Series S profile renders internally at **1280 × 720** and composes the output at **3840 × 2160** with the title's scaler. DLSS, frame generation and ray tracing were off. My separate native **1920 × 1080** run averaged **18.06 FPS**.

I tested on Windows 11 Pro with a **GeForce RTX 5070 Ti 16 GB**, **Core Ultra 7 265K** and **32 GB of installed RAM**. The 70-second run's p95 frame time was 39.1 ms and its longest frame was 95.6 ms. In a 250-second repeat I averaged **28.25 FPS**. Its 10-second windows ranged from 20.3 to 30.2 FPS. My next target is sustained 30 FPS with correct graphics before enabling ray tracing. I still need to test later scenes and fix the intermittent face and lighting artifacts. [Endurance results](measurements/2026-11-27-endurance.json)

I keep the [dated diary](DEVLOG.md) and [measured run data](measurements/2026-11-27.json) here. The repository contains documentation and measurements.

I submitted KPort to PortWatch for review. [Tracking request](https://github.com/4lwayz/portwatch-vi/issues/275)
