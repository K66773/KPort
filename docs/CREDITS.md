# Credits and provenance

I am **66773** (`K66773` on GitHub), KPort's maintainer. The runtime comes from multiple projects and contributors. Upstream names remain in its crate structure and source notices.

- [Marvisak/VIctory](https://github.com/Marvisak/VIctory): original runtime, loader, system API layer, graphics translation and shader infrastructure.
- [edsuuu/VI-BR-PORT](https://github.com/edsuuu/VI-BR-PORT/tree/94e5841537daed4596fa7126cbda714fe550925b): the base of my local renderer branch. Its documentation is preserved in [UPSTREAM.md](../UPSTREAM.md).
- [trustno1-coder/VIctory-NVIDIA](https://github.com/trustno1-coder/VIctory-NVIDIA): additional public NVIDIA work reviewed and adapted where local tests supported it, including the opt-in Present path.
- Contributors credited in inherited source and documentation retain their attribution. The aggregate source import does not claim authorship of their work.

The preview runtime source is **225d1586c6d95d0d2dfb5d2803d31f61f0333b46**. [source-provenance.json](../source-provenance.json) maps imported files to SHA-256 hashes. The release ships the same runtime executable, renamed to `KPort.exe`, with corresponding source at its release tag.

The runtime is **GPL-3.0-or-later**; see [LICENSE](../LICENSE). Dependencies retain their own licences. The BCPack interoperability-table exception is documented in [asset-policy.md](asset-policy.md) and is not claimed as my code.

The [Neptune investigation](../measurements/2026-11-28-neptune-shader-research.json) is separate research. I have not authenticated its public source as the announced Traffic/imgone binary release.
