# Change acceptance rule

I keep an immutable, measured reference. A cleaner face alone is not enough to adopt a change.

Before adopting an individual fix, I compare the face and the rest of the image: hair, sun and light placement, shadow edges, clothing and other materials, NPC faces and arms, glass/transparency, water and reflections, geometry and UI. I also check startup, crashes/device loss, frame-time distribution and long stalls, RAM/VRAM pressure and recovery after exit. Checks must cover the areas the change can affect; an untested scene is not declared correct.

I use comparable camera, lighting, scene, settings and texture quality. Identical scripted inputs do not by themselves guarantee identical rendered work. Different illumination cannot prove a face fix, and a short average cannot prove stable frame delivery. Diagnostic captures are separate from FPS measurements.

- **OK:** the relevant correctness and regression checks have passed within the stated test coverage.
- **Partial:** evidence is incomplete or the comparison is confounded; the change stays isolated.
- **Rejected:** a verified graphics, performance, startup, stability or resource-behavior regression remains; the change is not adopted.

I do not trade away the currently good hair or sun rendering to improve a face, omit rendering work to report a better FPS result, or promote a mixed fork on the strength of one clean screenshot. The reference remains available with executable hash, source revision, settings and results. Negative results stay in the diary. When a candidate fails, I return to the reference and investigate the cause rather than silently accepting the regression.

The current stage order is clean faces and stable 30 rendered FPS at 720p, then the same texture quality and stable 30 FPS at native 1080p, then actual GPU ray tracing. A local candidate, a published preview and a qualified stage are identified separately.
