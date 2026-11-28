# Build KPort

This repository contains the corresponding runtime source for preview `v0.1.0-preview.1`, based on snapshot `225d1586c6d95d0d2dfb5d2803d31f61f0333b46`. [source-provenance.json](../source-provenance.json) records imported file hashes. Launch scripts and presentation are maintained separately.

Use Windows x64, Rust **1.98.1**, and Visual Studio C++ build tools with a Windows SDK. The toolchain is pinned in `rust-toolchain.toml`.

```powershell
git clone https://github.com/K66773/KPort.git
cd KPort
cargo build -p victory --features diagnostics --profile diag --locked -j 1
```

The executable is `target\diag\victory.exe`. The download renames it to `KPort.exe` without changing its contents. See [QUICKSTART.md](QUICKSTART.md) to launch it.

The first build fetches public Rust dependencies. With a populated dependency cache, add `--offline`. No game files are needed to build the runtime.

## Checks

```powershell
cargo test -p xtask --locked
cargo test -p victory-shader --lib --profile diag --locked -- --test-threads=1
cargo test -p victory-gpu --lib --features diagnostics --profile diag --locked -- --test-threads=1
```

Some tests need private local inputs or GPU capabilities and are ignored or skipped on unsuitable machines. Generic CI does not prove native NVIDIA execution. Measurement records distinguish required hardware checks from broad library summaries.

Native quad/LOD/gather checks require hardware and WARP. Set `KPORT_REQUIRE_NVIDIA=1` to require NVIDIA for them. Keep game files, shader dumps, caches and private fixtures outside the repository.
