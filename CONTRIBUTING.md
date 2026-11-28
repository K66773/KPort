# Contributing

Keep changes focused and explain the concrete problem, resulting behavior and validation. Include the base revision, settings, resolution, scene and hardware for performance reports.

Changes must preserve overall image correctness, frame delivery, startup, stability and resource behavior. Provide comparable scene and hardware evidence for the improvement and relevant regression checks.

Count rendered frames over a declared interval. Distinguish internal render size from output size, and state DLSS, frame generation, ray tracing and lighting-replacement settings. Separate cold shader preparation from warmed gameplay. A higher average alone does not prove better frame delivery or correctness.

See [BUILD.md](docs/BUILD.md). Game inputs, dumps, caches and extracted assets remain local. Synthetic data and interoperability code belong in the source tree; follow [the asset policy](docs/asset-policy.md).

For bugs, include your release, GPU/driver, CPU, RAM, scene and reproduction steps. Share a short relevant log excerpt and check it for personal paths before posting.

Runtime contributions use GPL-3.0-or-later. Preserve attribution and explain the origin of adapted patches.
