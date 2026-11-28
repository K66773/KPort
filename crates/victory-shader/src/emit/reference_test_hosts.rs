//! Strict device coverage for private reference checks; no production code uses this module.
use super::host::Host;
use windows::Win32::Graphics::Dxgi::*;

pub(super) fn dump(native: &crate::native::NativeProgram, shader: &super::HostShader,
                   ir: &impl std::fmt::Debug, structure: &impl std::fmt::Debug) {
    let Some(dir) = std::env::var_os("KPORT_REFERENCE_DUMP_DIR") else { return };
    static NEXT: std::sync::atomic::AtomicUsize = std::sync::atomic::AtomicUsize::new(0);
    let index = NEXT.fetch_add(1, std::sync::atomic::Ordering::Relaxed);
    let dir = std::path::PathBuf::from(dir);
    std::fs::create_dir_all(&dir).expect("reference dump directory");
    let name = format!("{index:02}-{:?}-wave{}", native.stage, if native.wave64 { 64 } else { 32 });
    std::fs::write(dir.join(format!("{name}.dxil")), &shader.dxil).expect("DXIL reference dump");
    std::fs::write(dir.join(format!("{name}-structure.txt")), format!("{structure:#?}"))
        .expect("structure reference dump");
    std::fs::write(dir.join(format!("{name}-ir.txt")), format!("{ir:#?}"))
        .expect("IR reference dump");
}

pub(super) fn required_hosts() -> Vec<(&'static str, Host)> {
    let hardware = Host::new(false).expect("hardware SM 6.6 device required");
    // SAFETY: query the actual adapter of the valid D3D12 device.
    let desc = unsafe {
        let factory: IDXGIFactory4 = CreateDXGIFactory2(DXGI_CREATE_FACTORY_FLAGS(0))
            .expect("DXGI factory");
        factory.EnumAdapterByLuid::<IDXGIAdapter1>(hardware.device.GetAdapterLuid())
            .expect("hardware adapter").GetDesc1().expect("adapter description")
    };
    let end = desc.Description.iter().position(|&c| c == 0).unwrap_or(desc.Description.len());
    let name = String::from_utf16_lossy(&desc.Description[..end]);
    eprintln!("Reference tests hardware: {name}, vendor={:#06x}, device={:#06x}",
              desc.VendorId, desc.DeviceId);
    if std::env::var("KPORT_REQUIRE_NVIDIA").is_ok_and(|v| v == "1") {
        assert_eq!(desc.VendorId, 0x10de, "NVIDIA execution required for this validation");
    }
    let warp = Host::new(true).expect("WARP SM 6.6 device required");
    vec![("hardware", hardware), ("warp", warp)]
}
