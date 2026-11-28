# KPort validation history

Historical run records and qualifications. See the [progress report](PROGRESS.md) for current capabilities, release scope and remaining work.

## 2026-11-27 · First benchmark entry

I tested movement in the opening prison scene on my Windows 11 Pro machine (build 26200, NVIDIA driver 617.42). I start measuring once the 3D scene has loaded, repeat a scripted walking route and count distinct successful DXGI presents in a 70-second window. I keep the timed screenshots outside that window. The recorded runs ended at the test's planned stop.

| My run | Internal → output | Average FPS | p95 frame time | Slowest frame |
| --- | --- | ---: | ---: | ---: |
| Best repeat, build `35f6be1` | 1280 × 720 → 3840 × 2160 | **29.20** | 39.06 ms | 95.55 ms |
| Earlier run, same build | 1280 × 720 → 3840 × 2160 | 28.47 | 41.40 ms | 85.00 ms |
| Native 1080p | 1920 × 1080 → 1920 × 1080 | 18.06 | 69.30 ms | 167.24 ms |

All three measurements have DLSS, frame generation and ray tracing off. I use the title's scaler for the 720p profile. I count the native 1080p result separately. A 30 FPS average would mean 33.33 ms per frame. The frame time distribution still leaves room for visible drops, and I have measured only one short scene on one machine so far.

I kept the faster renderer after a separate candidate with imported texture and descriptor changes averaged 23.13 FPS. Camera positions and scene load differed, so I haven't attributed the slowdown to a specific patch. With an optional AVX2 transfer comparison, both phases averaged about 28.6 FPS in the same run. The AVX2 phase had a shorter p95 frame time, but the amount of drawing changed between phases. I'm leaving that option experimental.

I reproduced a shader error on the GPU in a separate test branch. When a console wave of 64 lanes was split into two 32-lane waves, lane 32 read the low half of a 64-bit mask. With the correction I checked all 64 lanes against three test masks. I'm tracking the game-side effect separately from that test. I still see intermittent face materials and blocky lighting in the gameplay captures. [VIctory-NVIDIA mask fix](https://github.com/trustno1-coder/VIctory-NVIDIA/pull/108)

### Projects I compared

| Project | What I found | How I read the FPS figures |
| --- | --- | --- |
| VIctory | Marvisak's Rust Xbox Series compatibility layer. Its loader, graphics translation and shader compiler are the foundation for my local fork. [Source](https://github.com/Marvisak/VIctory) | The upstream project covers more than my one measured scene. |
| VI-BR-PORT | Direct base of my benchmarked KPort revision. Native Windows D3D12, a GFX10 to DXIL translator, and changes for transfer scheduling and NVIDIA memory pressure. [Benchmarks at my base revision](https://github.com/edsuuu/VI-BR-PORT/blob/94e5841537daed4596fa7126cbda714fe550925b/docs/BENCHMARKS.md) | Its test reports 26.6–27.9 FPS in the prison walk on an RTX 4060 Ti 8 GB and Core i7-13700K. It uses Series S and a 1080p window. The published method averages the renderer's log samples and doesn't establish the internal resolution. |
| VIctory-NVIDIA | A VIctory fork with NVIDIA tuning based in part on foxhound, with DLSS and frame-generation options. [Source](https://github.com/trustno1-coder/VIctory-NVIDIA) | The project's reported 26–30 rendered FPS uses an RTX 5070 and a 1440p output with DLSS. PortWatch separately lists 20 FPS without frame generation in its assessment. [PortWatch source data](https://github.com/4lwayz/portwatch-vi/blob/main/data/tracker.json) |
| CGBJ / Cool Fox | I checked the Cool Fox continuation, which works on texture residency and 32-lane shader support. The original `codec-d/cool_fox` repository returned 404 at the time of review. [Continuation](https://github.com/DoubleGhosty/cool_fox) | I didn't find a matching run with a disclosed duration, internal resolution and frame timing. |
| Belobug | A VIctory fork aimed at AMD Radeon. The PortWatch data marks the original repository as removed. [PortWatch source data](https://github.com/4lwayz/portwatch-vi/blob/main/data/tracker.json) | PortWatch reports about 22 FPS on an RX 9070 XT with 64 GB of RAM. That measurement covers a different machine and workload. |

The [run record](measurements/2026-11-27.json) has the original measured values, capture configuration and build identifiers. I add an entry when I have a new result I can tie to a build, scene and measurement window.

## 2026-11-27 · Extended walking test

I ran my existing KPort build `35f6be1` on the opening prison route for a 250-second measurement window. I saw all 68 scripted input spans and counted 7,062 distinct successful presents. I averaged **28.25 FPS**. Across consecutive 10-second windows, I measured **20.3–30.2 FPS**. My p95 frame time was 43.6 ms, p99 was 83.2 ms and the longest frame was 411.8 ms. I recorded 18 frames over 150 ms and 3 over 300 ms.

I used the same RTX 5070 Ti and Series S profile as my short run, with a 720p internal render and 4K composed output. DLSS, frame generation and ray tracing were off. I stopped the benchmark as planned. This extends my evidence for the opening scene. I still need longer tests in other scenes and repairs for the visible lighting artifacts. [Endurance measurements](measurements/2026-11-27-endurance.json)

The last 80 seconds averaged 29.98 FPS, with lower draw counts than the earlier sections. All 18 frames over 150 ms occurred earlier. I'm using the full route to judge sustained performance.

## 2026-11-27 · Visual regression series and a memory failure

I collected **129 new local screenshots** from two private save copies using build `4118bcf`. I checked the early character shots, prison room, corridor, common room, office conversation and several exterior shots. I reproduced colored tiles on an early NPC's face and neck and on the guard's forearms. I also recorded the reported dark face bands and strong highlights, but I haven't established whether their cause is a material channel or the lighting path. The screenshots stay local.

I scheduled 192 captures. The first run completed its 96 captures and ended at my planned stop. The second produced 33 captures before an allocation failure and exit `0xc0000409`. Just before the failure, my sampler recorded only **6.7 MiB of available system commit** and **237.3 MiB of available physical RAM**. The log reports a failed 1,886,697-byte allocation. I have evidence of memory pressure, but no stack identifying whether that allocation belongs to capture, asset streaming or pipeline work. I used no process RAM cap.

These capture runs are **not new FPS measurements** and don't establish complete story coverage. My split-wave mask correction has passed its separate GPU test; its effect on gameplay graphics and FPS still needs a controlled comparison. [Visual-series measurements](measurements/2026-11-27-visual-series.json)

## 2026-11-27 · Mask correction measured; screenshot failure traced

I measured the mask-corrected build `c444b82` on my same 70-second prison route. I counted 2,024 distinct successful DXGI presents, averaging **28.91 FPS**, with p95 42.4 ms and a longest frame of 207.2 ms. Four frames exceeded 150 ms. The test ended at my planned stop. I used the 720p internal / 4K composed profile with DLSS, frame generation and ray tracing off. This run does **not** demonstrate a performance gain over my older 29.2 FPS repeat or sustained 30 FPS. Different camera positions also prevent a firm picture-quality conclusion. [Mask comparison measurements](measurements/2026-11-27-mask.json)

I subsequently traced the visual-series allocation failure to the optional PNG screenshot writer: `capture::chunk -> encode -> save_pixels -> save_present_shot`. I used reconstructed symbols only after verifying identical executable bytes, section addresses and unwind data; the original and rebuilt CodeView identifiers differ. I removed the growing final PNG buffer from file capture and made the large pixel and compression buffers use fallible allocation. The repair is local revision `68eba064`; all **eight capture tests passed**, including unchanged PNG pixels, allocation-error handling and output-error propagation. I haven't deliberately exhausted system memory to claim complete OOM recovery.

I also isolated the BC7 channel-rotation correction from the earlier descriptor/resource changes. Its eleven executed BCPack tests passed; two other tests were skipped. I am checking its game-side result separately. Colored skin tiles, face lighting and excessive highlights remain open until the image comparison proves otherwise.

## 2026-11-27 · Larger worker pools did not improve my run

I compared two worker configurations on the same immutable build `68eba064`, using the same 70-second prison route, private save seed and 720p internal / 4K composed profile. Both runs had DLSS, frame generation and ray tracing off. With the existing **8 translation / 6 preparation / 4 landing workers**, I averaged **26.01 FPS**, with p95 67.9 ms and a longest frame of 319.2 ms. With **12 / 8 / 6**, I averaged **24.36 FPS**, with p95 79.1 ms and a longest frame of 446.8 ms. Both completed every scripted input and ended at my planned stop.

I am **not adopting the larger pools**. The scene/camera workload and background scheduling differ between whole runs, and available system commit fell to 1,547.9 MiB in the control and 621.5 MiB in the larger-pool run. Those differences limit attribution. Neither run beats my older 29.2 FPS result. [Worker-pool measurements](measurements/2026-11-27-worker-pools.json)

My new 31-image early-scene check showed the previously tiled NPC face clean in that launch, but Lucia still had strong light and dark skin patches. That does not prove an intermittent material issue fixed. A detailed capture at second 111 instead caught the white cutscene transition and prison courtyard, so I rejected it as evidence about the diner face and am moving that capture earlier.

## 2026-11-27 · Reproduced a pixel-discard error on my NVIDIA card

I brought in the small shader reference cases from [VIctory PR 3583](https://github.com/Marvisak/VIctory/pull/3583), pinned at `f0191df`. I made hardware and WARP execution mandatory, required DXIL validation, checked every covered triangle pixel and added a case that kills every pixel. Before the correction, my RTX 5070 Ti passed the triangle-edge cases but failed quad-neighbour reads and texture LOD after a discard, for both console wave32 and wave64 inputs. WARP passed those same cases.

I traced the emitted DXIL to a per-pixel branch where the console decides for the whole wave. Pixels left before neighbouring pixels finished their quad operations; the terminal null-export path also returned without explicitly discarding. My isolated correction keeps these particular mask branches wave-wide and discards empty waves. The new quad, LOD and gather checks now pass on both devices, including the fully killed case. The broader shader unit-test result is **290 passed, 0 failed, 4 ignored**. Some older checks skip internally, so I do not treat their successful harness result as full device coverage.

This is a reproducible translator correction, **not a verified face fix or an FPS gain yet**. I am checking the early scenes on a separate immutable executable before replacing my preserved gameplay baseline. [Reference measurements](measurements/2026-11-27-pixel-helpers.json)

I also completed the stationary-camera BC7 control: **28.84 versus 28.34 FPS** over 70 seconds, with median drawing loads of 4,349.5 and 4,346 draws per frame. Both used internal 720p / composed 4K, without DLSS, frame generation or ray tracing. This one comparison does not establish a large BC7 slowdown, nor does it prove stable 30 FPS during movement. My best short moving-route result remains 29.2 FPS.

## 2026-11-28 · Pixel correction: gameplay benefit still unproved

I measured the isolated pixel-discard correction in the original 70-second prison walking route: **24.16 FPS**, 1,691 distinct successful DXGI presents, p95 **63.75 ms**, p99 **154.04 ms**, and a longest interval of **2,054.47 ms**. All scripted inputs completed and I ended the run at the planned stop. The profile is still **internal 720p / composed 4K**, with DLSS, host frame generation and ray tracing off. I have **not promoted this candidate**. [Run data](measurements/2026-11-28-pixel-walk.json)

This result is worse than my previous 26.01 FPS BC7 control, but the median scene load also rose from **4,091 to 5,459 draws per frame**. Background pressure differed: system available RAM reached 508 MiB in the paging samples; the process-memory samples showed a minimum 1,068.8 MiB of system commit headroom. The game reached about **24.5 GiB of private committed memory** and **16.3 GiB resident**. These are different memory measures. I observed system paging spikes, but the four longest stalls touched no recorded game-PID hard faults; this does not establish which component caused the stalls.

The complete recording-summary windows reported **0.0 ms of pipeline wait** and about **3.32 ms of dynamic descriptor searching across all recording threads per frame**. Those summaries cover 1,489 of the window's 1,691 presents; they are not complete evidence against every possible shader or driver stall. The device-wide NVIDIA utilization samples had a median 58%, which I do not interpret as a measured game-only GPU bottleneck.

I reviewed **23 new early-scene images**. The diner and prison load, but facial patches and block-shaped hair/light artifacts remain. The synthetic translator correction therefore has not yet proved a full face fix. I am separately testing the [dynamic descriptor bitset proposal](https://github.com/trustno1-coder/VIctory-NVIDIA/pull/444): three scalar-model equivalence checks pass, and the descriptor library reports 42 passed / 0 failed / 1 ignored. Older hardware tests can return early without a device, so I will require the game comparison before claiming integration or FPS improvement. My preserved best short movement result remains **29.2 FPS**, and sustained 30 FPS remains unproved.

## 2026-11-28 · Descriptor experiment and graphics-queue timings

I measured the isolated descriptor bitset in a matched stationary-camera pair: **29.99 FPS** for the pixel-corrected control and **30.00 FPS** for the bitset. Descriptor searching fell from 2.446 to 2.285 ms per frame, summed across recording threads. That is a small CPU saving, and the 30 FPS cap limits this comparison. I still saw the known window/hair/light artifacts. In the walking route, the bitset averaged only **22.04 FPS**, with p95 **90.76 ms** and a longest interval of **1,012.74 ms**. I have not promoted it.

I then ran the same bitset executable with diagnostic GPU timestamps around graphics-queue submissions. That separate run averaged **25.79 FPS**, with p95 **66.69 ms**, a longest interval of **252.80 ms**, and six intervals above 150 ms. The reported-window medians were **16.5 ms inside graphics submissions** and **21.65 ms between them** per frame. These stamps cover the graphics queue, arrive with a delay, and include any synchronization inside submissions. The gaps also include pacing and waits for other queues. They do not measure whole-device idle time, and the added timestamp lists mean this run is not evidence of an FPS improvement from a patch.

Available physical RAM fell below 0.5 GiB in both walking cases, with system paging activity. This is a reason to keep investigating CPU and memory work alongside shader correctness, not proof that one component caused every stall. All these cases use **internal 720p / composed 4K**, without DLSS, frame generation, ray tracing or a process RAM cap. My preserved best remains 29.2 FPS over 70 seconds; sustained 30 FPS and native 1080p at that rate remain unproved. I am next validating the [dense active-buffer bookkeeping proposal](https://github.com/trustno1-coder/VIctory-NVIDIA/pull/448) without changing refresh intervals or graphics settings. [Measurement details](measurements/2026-11-28-descriptor-and-gpu.json)


## 2026-11-28 · Disk headroom restored; dense-buffer change not promoted

I found my system drive down to about **0.54 GiB free**. I copied an older, unused default KPort/Victory cache to G:, compared the full contents of **333,880 files with SHA-256**, then preserved the old path with a directory junction and removed the verified redundant copy. The cache contains **14.36 GiB** of data. C: had about **15.26 GiB free** immediately afterward. My current benchmarks already used a separate cache on G:.

Before this recovery, a control launch ended with a title-image null read before the measurement gate. I kept its dump and logs locally and gave it no FPS result. The pre-exception samples still showed 3.3 GiB of physical RAM and 11 GiB of commit headroom. I have not proved what caused the crash. The repeated control and candidate below both reached their planned ends.

I tested the [dense active-buffer proposal](https://github.com/trustno1-coder/VIctory-NVIDIA/pull/448) in isolation. Its five independent container models pass, and the relevant library reports 10 passed / 0 failed / 1 optional timing check ignored. The 70-second walking comparison was **25.77 FPS for my pixel-corrected control and 23.74 FPS for the dense candidate**. Their p95 frame times were **64.70 and 80.67 ms**; longest intervals were **585.25 and 848.51 ms**. The reported median CPU time joining copy spans fell from **2.6 to 1.0 ms**, while waiting at list close remained **1.9 ms**. That did not deliver a gameplay FPS gain in this pair. I have not promoted it. [Measurements](measurements/2026-11-28-dense-and-recovery.json)

The contacts show substantially different camera positions despite the same timed inputs, and the median drawing loads were 3,920.5 and 3,670 draws per frame. This prevents a clean causal attribution of the FPS difference. Known hair, window and light artifacts remain. Both cases used internal 720p / composed 4K, without DLSS, frame generation, ray tracing or a process RAM cap. My preserved best short result is still 29.2 FPS, not sustained 30 FPS.

I separately checked the [host-heap identity correction](https://github.com/trustno1-coder/VIctory-NVIDIA/commit/47747d62369a90bd708840622f13c7f55559a6f3). The descriptor library reports **48 passed / 0 failed / 1 ignored**. I explicitly selected the dedicated ownership test as a second invocation: it executed on my RTX 5070 Ti and passed, rejecting a stale heap identity while allowing the allocating heap to release its slots. This validates the isolated ownership rule, not an in-game face fix or an FPS gain. Those effects still need a game test.


## 2026-11-28 · Allocator reuse: lower sampled memory, no verified FPS gain

I tested a separate VIctory-NVIDIA correctness branch, local revision `2d5e7cb5`. It combines the [heap-generation ownership correction](https://github.com/trustno1-coder/VIctory-NVIDIA/commit/47747d62369a90bd708840622f13c7f55559a6f3) with my opt-in pool for completed state-prelude command allocators and lists. The earlier dense-buffer experiment is excluded. The combined descriptor suite reports **48 passed / 0 failed / 1 ignored**, plus one CPU pool test. I explicitly ran both dedicated NVIDIA checks on my RTX 5070 Ti: stale heap ownership was rejected, and an allocator was reused only after completion/reset while the two GPU copies returned the expected bytes.

I then used the same executable and settings for three 70-second walking windows, keeping the first exposure and warm repeat separate:

| Case | Successful presents | FPS | p95 / p99 frame time | Longest interval |
| --- | ---: | ---: | ---: | ---: |
| Legacy allocators, first launch | 1,751 | 25.014 | 80.108 / 172.583 ms | 462.641 ms |
| Allocator reuse enabled | 1,731 | 24.729 | 74.535 / 193.008 ms | 420.267 ms |
| Legacy allocators, repeat | 1,812 | 25.886 | 69.240 / 102.661 ms | 170.063 ms |

All three reached their planned ends. The pool was active and repeatedly reused completed allocator/list pairs, with at most 64 idle pairs retained. In the measured windows, its median private commit was **23,670 MiB**, versus **24,689 / 24,164 MiB** for the two legacy cases. Median resident memory was **15,858 MiB**, versus **16,771 / 16,233 MiB**. These are roughly five-second samples. The camera, drawing load and background state differed, so I have not isolated that memory difference as a causal saving. The warm legacy control delivered frames better. **I have not enabled the pool as a default FPS fix.** [Measurements](measurements/2026-11-28-preludes-and-visuals.json)

I also reviewed **100 private captures** from early diner/prison scenes, testing retention of previous textures while new ones load. The pictures show changes in clothes, specular highlights and window/hair lighting. Further controls with the same retention setting also vary between dark and strongly orange hair, so I cannot attribute that appearance difference to the setting alone. I have not promoted the retention change or called the faces fixed. Many pictures show the same stationary window; this is not story-wide coverage. No game images are published here.

These tests remain internal **720p / composed 4K**, without DLSS, frame generation, ray tracing or a process RAM cap. My preserved best short result remains 29.2 FPS; sustained 30 FPS is unverified. I preserved a copy of the save written during my manual playtest and queued a later-scene reload, plus a fresh 1080p render-size probe with graphics-queue timestamps. Their results are still pending.

## 2026-11-28 · Native 1080p still needs work; later scenes reproduced

I measured two more native 1920 × 1080 prison walks on my RTX 5070 Ti, with DLSS, frame generation and ray tracing off and no process RAM cap. The first averaged **16.69 FPS over 70 seconds** (p95 161.5 ms, maximum 588.7 ms). A warm repeat averaged **18.66 FPS** (p95 131.3 ms, maximum **1,166.9 ms**). The repeat still had two intervals above one second. These are not stable 30 FPS results, and I do not claim a causal improvement between the runs: the draw workload, camera/NPC state, photo schedule and cache/background state differ. Both also include GPU timestamp diagnostics. My older **29.2 FPS** result remains a separate **720p internal** measurement.

I verified all seven expected photo poses in the repeat. I recovered the first diagnostic's existing raw measurement using its declared three-photo schedule after the standard seven-photo analyzer rejected it; I did not relaunch or alter its metadata. Available physical RAM fell below 1 GiB in both runs. Graphics-submission time and submission gaps remain separate observations, not an additive GPU/CPU bottleneck proof.

My separate 50-image series reached the interview room, Chapter I, coastal/pool scenes and the boat sequence titled **Angeltour**. It contains 49 unique previews. I still see pale/white water and multicolored beard/neck pixels. This proves later scene/cinematic loading, not mission completion or story-wide performance.

I adapted the earlier narrowly targeted integer light-mask stores to my current pixel-correct translator in a separate, disabled-by-default candidate. The shader library reports **291 passed, 0 failed, 5 ignored**; a separate mandatory NVIDIA oracle verified **88 3D texture dispatches** bit for bit. This is not a confirmed face fix or FPS gain. In particular, my current preserved translator lacks the older NaN scrub, and an earlier NVIDIA format probe preserved its 16 tested patterns through float stores as well.

I also found C: nearly full. I moved **8,297,921,520 bytes** of my native BVH assets to G:, checked matching SHA-256 hashes and kept their original paths through a directory junction. That restored about 8.75 GB free at that point. I have not attributed the disk growth to a specific process or claimed an FPS gain from this move. The post-move game launch remains to be checked. [Measurements and limitations](measurements/2026-11-28-native-and-later-scenes.json)

## 2026-11-28 · Reproduced an early copy-back completion error on NVIDIA

I found a correctness problem in an option enabled in my fast profile: `VICTORY_CARD_COMPARE_EVERY=30`. My new isolated NVIDIA test writes a previously cold GPU output range and immediately waits through the renderer's `settle_for_fence` path. On the unchanged parent, the second output is still zero in CPU memory after that wait returns. Full comparisons and the separate `CARD_COMPARE_HOT=4` covered-fence policy pass the same test.

I changed legacy `EVERY` requests to use the existing scheduler that keeps those ranges owed until their comparisons and fetches complete. Old profiles explicitly setting `HOT=0` are covered too; a positive `HOT` takes priority. The default full-comparison policy stays unchanged. Five independent NVIDIA policy processes now verify **60 immediate output checks**, a separate **40-round mixed CPU/GPU ownership test** passes, and **eight scheduling model tests** pass. The writer in this oracle is a GPU buffer copy through the renderer's actual shadow/relay path; it is not a dispatch of the complete game shaders.

This is a verified synchronization regression and a tested source correction, **not proof that it caused my guest crash, face defects or white water**. Source-fix gameplay validation remains pending.

I also completed native 1080p controls without changing the executable: full comparisons averaged **18.77 FPS over 70 seconds**, p95 **114.7 ms**, longest frame **916.4 ms**. The fence-covered `HOT=4` comparison averaged **17.74 FPS**, p95 **141.0 ms**, longest frame **1,238.7 ms**. Both completed the route and planned stop. Their camera/NPC state and draw workloads differ, so I do not claim causal speed differences. I am not adopting `HOT=4` as a performance improvement. A separate timestamp-disabled attempt crashed before its full measurement window, so it has no valid FPS result.

The face, lighting and water defects remain open. My best older 29.2 FPS result still uses internal 720p, and stable native 30 FPS has not been achieved. [Results and test scope](measurements/2026-11-28-copyback-fence-contract.json)

## 2026-11-28 · Correction: render resolution and original lighting are separate

I audited the actual settings of my best 720p, endurance and recent 1080p cases. They enable an ambient stand-in that replaces indirect light; the fast profile also adds custom outside, key and air lighting. My earlier descriptions omitted this material qualification. The recorded FPS values remain the observed values, but **native 1080p means render resolution, not fully native graphics**. The older 18.06 FPS profile also explicitly skipped pipelines. I have corrected the front-page description and preserved the raw runs.

Neither 29.2 FPS at 720p nor the later 1080p controls satisfies my target of stable 30 FPS with correct graphics. My new original-lighting probe records an output binding only; its GPU execution and visible correctness still need separate verification. [Audited settings and limits](measurements/2026-11-28-lighting-qualification.json)

## 2026-11-28 · Neptune paired-wave research; my pixel fix remains necessary

I inspected a public [ProjectNeptune source snapshot](https://github.com/PossiblyPix/ProjectNeptune/tree/3f5b4d5abf3205e581c5ff47bd660ec9ee2df124). I have not authenticated it as the announced Traffic/imgone release or verified a new downloadable binary. Its compute translator can run a logical 64-lane console wave in paired form on NVIDIA hardware with 32-lane waves.

My hardened checks require NVIDIA, DXIL validation, actual dispatch and matching readbacks. **24 synthetic dispatches pass.** The translator also translates, validates and creates NVIDIA pipelines for two local native programs refused by my previous compiler. That second check does not dispatch those title programs.

The unmodified snapshot fails my strict NVIDIA quad-helper and post-discard LOD checks, while WARP passes; the separate gather and point-sampling group passes both devices. I adapted my existing pixel null-exit correction to this research branch. All three required NVIDIA/WARP reference groups then pass. The resulting library reports **292 passed, 0 failed, 5 ignored**; some other optional GPU cases still report skipped execution, so that summary is not blanket native-GPU coverage. The 24 paired dispatches and two local pipeline checks were explicitly selected and required.

I am integrating only the shader crate into a separate KPort candidate, retaining my renderer and test mode without ray tracing. Application-build, actual binding and game validation remain pending. **No Neptune FPS gain, visible face/water fix or stable 30 FPS result is claimed.** [Evidence scope](measurements/2026-11-28-neptune-shader-research.json)

## 2026-11-28 · Renderer validation and historical control

I repeated the archived `35f6be1` executable with the same binary hash, runtime settings, save seed and scripted route. It delivered **24.60 FPS over 70 seconds**, compared with the original 29.20. All 1,722 measured presents succeeded. Both runs use **1280 × 720 internal rendering, composed to 3840 × 2160**. Different camera and lighting states limit direct performance attribution.

Validation build `4dae0465` preserves that renderer, texture decoder and shader translator, adding title-bar RAM/VRAM and frame-time telemetry with visibility-aware FPS accounting. Its native RTX 5070 Ti minimize/restore and caption checks passed. A 70-second moving control measured **26.93 FPS** (p95 **61.0 ms**, maximum **308.8 ms**). Changing delayed memory comparisons to full comparisons measured **26.96 FPS** (p95 **62.2 ms**, maximum **318.8 ms**). Both completed all scripted inputs and seven comparison captures. These short controls do not establish stable 30 FPS or a causal speedup.

Faces, intermittent colored face/arm tiles and some lighting artifacts remain unresolved. Directly sunlit face views can look cleaner than shaded views; that is not proof of corrected materials or lighting. Fast-profile indirect lighting is replaced; DLSS, frame generation and actual ray tracing are off.

The published preview remains `225d1586`. The validation binary and replacement media are not yet part of a new download. [Measurement records](measurements/2026-11-28-recovered-baseline.json)

## 2026-11-28 · Full copy-back and verified output dimensions

I measured two more complete 70-second prison walks on my RTX 5070 Ti system. With internal 720p and 4K composition, build `f37a9297` averaged **28.54 FPS**, with p95 **50.41 ms** and a longest frame of **527.65 ms**. The explicit 1080p composition test, `ddb5d446`, averaged **26.69 FPS**, with p95 **64.75 ms** and a longest frame of **665.78 ms**. Its internal rendering remains 720p. I verified the output against the actual swap-chain dimensions and all seven screenshots.

Both tests used full copy-back, without DLSS, frame generation, ray tracing or a process RAM cap. I kept screenshots outside the measurement window and observed the system for 90 seconds after the planned stop. Camera and NPC differences limit the comparison. The newer output test is not a demonstrated improvement, and a white facial streak remains visible. I have not replaced the preview download or claimed stable 30 FPS. [Run records](measurements/2026-11-28-full-copyback-output.json)

I also added an embedded player for the existing preview.1 gameplay recording to the project page. The footage remains explicitly identified as preview.1 rather than the newer validation builds.

## 2026-11-28 - Later story checkpoint reproduced on NVIDIA

I completed a bounded 20-minute world observation from the prison opening through the interview room, store/escape tutorial scenes and Chapter I to the boat sequence and ordinary boat controls. The run ended at its planned stop without an unexpected crash. I reviewed all 199 original captures. Periodic full-resolution captures make this a coverage and graphics diagnostic, not a clean FPS benchmark; a fully completed mission and whole-story stability remain unverified.

I then reloaded the saved later checkpoint and reproduced the boat conversation and normal boat-control view. A separate 75-second cinematic window with no captures or control inputs delivered 2,080 successful visible presents: **27.73 FPS**, p95 **58.6 ms**, p99 **109.9 ms**, maximum **362.8 ms**, with 14 intervals over 150 ms. This still has stutter and does not establish stable 30 FPS or a causal performance improvement.

Both tests use **1280 x 720 internal rendering with a 3840 x 2160 composite**, without DLSS, frame generation, ray tracing or a process RAM cap. The indirect-light stand-in remains enabled. Facial patches, colored skin tiles and pale/white water remain open. The long run reached 21.3 GiB resident memory while system-available RAM fell to about 704 MiB on this shared 32-GB PC; this alone does not establish a memory leak. The downloadable preview is unchanged. [Measurements and scope](measurements/2026-11-28-story-coverage-and-boat-reload.json)

![Later checkpoint after reload; internal 720p, composed 4K](https://github.com/user-attachments/assets/e1a7c70c-c948-4155-8114-928d8d40c4ad)
