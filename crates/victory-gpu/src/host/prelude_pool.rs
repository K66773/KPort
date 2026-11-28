//! Opt-in reuse of completed lists' state preludes. Main recorded command
//! lists keep their original allocator and replay semantics.
use super::{Host, Prelude};
use std::sync::{
    Mutex, OnceLock,
    atomic::{AtomicU64, Ordering},
};

pub(super) fn on() -> bool {
    static ON: OnceLock<bool> = OnceLock::new();
    *ON.get_or_init(|| std::env::var_os("VICTORY_POOL_PRELUDES").is_some_and(|v| v == "1"))
}

fn limit() -> usize {
    static LIMIT: OnceLock<usize> = OnceLock::new();
    *LIMIT.get_or_init(|| {
        std::env::var("VICTORY_MAX_PRELUDES")
            .ok()
            .and_then(|v| v.parse().ok())
            .unwrap_or(64)
            .min(1024)
    })
}

static IDLE: Mutex<Vec<Prelude>> = Mutex::new(Vec::new());
// Reuses, outstanding leases, returned leases, discarded excess pairs.
static COUNTS: [AtomicU64; 4] = [const { AtomicU64::new(0) }; 4];

/// Returns an idle object, or drops it after releasing the pool lock. A
/// COM final release may enter the driver; it must not run under this lock.
fn keep<T>(pool: &Mutex<Vec<T>>, value: T, limit: usize) -> bool {
    let mut guard = pool.lock().unwrap_or_else(|e| e.into_inner());
    if guard.len() < limit {
        guard.push(value);
        true
    } else {
        drop(guard);
        drop(value);
        false
    }
}

/// The HostList owns this lease until reset after its last submission, or
/// destruction at the same point that previously freed its private prelude.
pub(super) struct Lease(Option<Prelude>);

impl Lease {
    pub(super) fn pair(&self) -> &Prelude {
        self.0.as_ref().expect("a live prelude lease")
    }
}

impl Drop for Lease {
    fn drop(&mut self) {
        if let Some(pair) = self.0.take() {
            COUNTS[1].fetch_sub(1, Ordering::Relaxed);
            COUNTS[2].fetch_add(1, Ordering::Relaxed);
            if !keep(&IDLE, pair, limit()) {
                COUNTS[3].fetch_add(1, Ordering::Relaxed);
            }
        }
    }
}

pub(super) fn take(host: &Host) -> Option<Lease> {
    let pair = { IDLE.lock().unwrap_or_else(|e| e.into_inner()).pop() };
    let pair = match pair {
        Some(pair) => {
            COUNTS[0].fetch_add(1, Ordering::Relaxed);
            pair
        }
        None => host.make_prelude()?,
    };
    COUNTS[1].fetch_add(1, Ordering::Relaxed);
    Some(Lease(Some(pair)))
}

pub(super) fn report() {
    if on() {
        let idle = IDLE.lock().unwrap_or_else(|e| e.into_inner()).len();
        let [reused, leased, returned, discarded] =
            COUNTS.each_ref().map(|c| c.load(Ordering::Relaxed));
        tracing::info!(
            idle,
            limit = limit(),
            leased,
            reused,
            returned,
            discarded,
            "state prelude reuse pool (counts, not memory byte estimates)"
        );
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use std::sync::Arc;

    #[test]
    fn excess_destruction_runs_outside_the_pool_lock() {
        struct Probe(Arc<Mutex<Vec<Probe>>>, Arc<AtomicU64>);
        impl Drop for Probe {
            fn drop(&mut self) {
                assert!(
                    self.0.try_lock().is_ok(),
                    "final release ran under pool lock"
                );
                self.1.fetch_add(1, Ordering::Relaxed);
            }
        }
        let pool = Arc::new(Mutex::new(Vec::new()));
        let dropped = Arc::new(AtomicU64::new(0));
        assert!(!keep(&pool, Probe(pool.clone(), dropped.clone()), 0));
        assert_eq!(dropped.load(Ordering::Relaxed), 1);
        assert!(keep(&pool, Probe(pool.clone(), dropped.clone()), 1));
        assert!(!keep(&pool, Probe(pool.clone(), dropped.clone()), 1));
        assert_eq!(dropped.load(Ordering::Relaxed), 2);
        let old = std::mem::take(&mut *pool.lock().unwrap());
        drop(old);
        assert_eq!(dropped.load(Ordering::Relaxed), 3);
    }

    #[test]
    #[ignore = "requires NVIDIA, VICTORY_POOL_PRELUDES=1 and VICTORY_MAX_PRELUDES=64"]
    fn nvidia_completed_prelude_is_reused_after_list_reset_and_copies_correct_bytes() {
        use windows::Win32::Foundation::{CloseHandle, WAIT_OBJECT_0};
        use windows::Win32::Graphics::{Direct3D12::*, Dxgi::*};
        use windows::Win32::System::Threading::{CreateEventW, WaitForSingleObject};
        use windows::core::Interface;
        assert!(
            on(),
            "the shared-prelude path must be enabled for this test"
        );
        assert_eq!(limit(), 64, "this test requires an isolated 64-entry pool");
        assert!(IDLE.lock().unwrap().is_empty(), "run this test alone");
        let host = super::super::host().expect("a real D3D12 device is required");
        // SAFETY: a live device's adapter and ordinary DXGI enumeration.
        let desc = unsafe {
            CreateDXGIFactory2::<IDXGIFactory4>(DXGI_CREATE_FACTORY_FLAGS(0))
                .unwrap()
                .EnumAdapterByLuid::<IDXGIAdapter1>(host.device.GetAdapterLuid())
                .unwrap()
                .GetDesc1()
                .unwrap()
        };
        assert_eq!(desc.VendorId, 0x10de, "this test must execute on NVIDIA");
        let end = desc
            .Description
            .iter()
            .position(|&u| u == 0)
            .unwrap_or(desc.Description.len());
        eprintln!(
            "prelude pool test on {} vendor={:#x} device={:#x}",
            String::from_utf16_lossy(&desc.Description[..end]),
            desc.VendorId,
            desc.DeviceId
        );

        fn wait(fence: &ID3D12Fence, value: u64) -> bool {
            // SAFETY: own fence/event, closed on both success and failure.
            unsafe {
                let event = CreateEventW(None, false, false, None).unwrap();
                let ok = fence.SetEventOnCompletion(value, event).is_ok()
                    && WaitForSingleObject(event, 5000) == WAIT_OBJECT_0;
                let _ = CloseHandle(event);
                ok
            }
        }
        fn record(pair: &Prelude, source: &ID3D12Resource, dest: &ID3D12Resource) {
            // SAFETY: this allocator is either new or behind a completed
            // private fence. Upload/readback buffers have their copy states.
            unsafe {
                pair.0.Reset().unwrap();
                pair.1.Reset(&pair.0, None).unwrap();
                pair.1.CopyBufferRegion(dest, 0, source, 0, 4);
                pair.1.Close().unwrap();
            }
        }
        fn read(back: &ID3D12Resource) -> u32 {
            // SAFETY: called only after the copy fence has completed.
            unsafe {
                let mut data = std::ptr::null_mut();
                back.Map(0, Some(&D3D12_RANGE { Begin: 0, End: 4 }), Some(&mut data))
                    .unwrap();
                let value = data.cast::<u32>().read_volatile();
                back.Unmap(0, Some(&D3D12_RANGE { Begin: 0, End: 0 }));
                value
            }
        }
        let (source, mapped) = host.upload_buffer(64).unwrap();
        let back = host.read_back_buffer(64).unwrap();
        let first = host.new_list().unwrap();
        assert!(
            first.pooled_prelude.lock().unwrap().is_none(),
            "use the lazy-prelude default"
        );
        *first.pooled_prelude.lock().unwrap() = Some(take(host).unwrap());
        let first_allocator = first
            .pooled_prelude
            .lock()
            .unwrap()
            .as_ref()
            .unwrap()
            .pair()
            .0
            .as_raw();
        // SAFETY: only the CPU writes mapped upload memory, before submission.
        unsafe { mapped.cast::<u32>().write_volatile(42) };
        {
            let held = first.pooled_prelude.lock().unwrap();
            record(held.as_ref().unwrap().pair(), &source, &back);
        }
        // SAFETY: plain creation of private fences.
        let block: ID3D12Fence =
            unsafe { host.device.CreateFence(0, D3D12_FENCE_FLAG_NONE).unwrap() };
        let done: ID3D12Fence =
            unsafe { host.device.CreateFence(0, D3D12_FENCE_FLAG_NONE).unwrap() };
        struct Cleanup(ID3D12CommandQueue, ID3D12Fence, ID3D12Fence);
        impl Drop for Cleanup {
            fn drop(&mut self) {
                // Unblock/drain even if an assertion fails; buffers declared
                // above this guard remain live until this cleanup completes.
                unsafe {
                    let _ = self.1.Signal(1);
                    let _ = self.0.Signal(&self.2, 3);
                }
                let _ = wait(&self.2, 3);
            }
        }
        let _cleanup = Cleanup(host.queue.clone(), block.clone(), done.clone());
        // SAFETY: closed list, retained by first; no allocator reset while
        // this deliberately blocked GPU submission is outstanding.
        unsafe {
            host.queue.Wait(&block, 1).unwrap();
            let held = first.pooled_prelude.lock().unwrap();
            host.queue
                .ExecuteCommandLists(&[Some(held.as_ref().unwrap().pair().1.cast().unwrap())]);
            host.queue.Signal(&done, 1).unwrap();
            assert!(done.GetCompletedValue() < 1);
        }
        let other = take(host).unwrap();
        assert_ne!(
            other.pair().0.as_raw(),
            first_allocator,
            "an in-flight allocator was reused"
        );
        unsafe { block.Signal(1).unwrap() };
        assert!(wait(&done, 1), "first copy did not finish");
        assert_eq!(read(&back), 42);
        first.close();
        first.reset();
        assert!(first.pooled_prelude.lock().unwrap().is_none());
        let reused = take(host).unwrap();
        assert_eq!(
            reused.pair().0.as_raw(),
            first_allocator,
            "reset did not return the prelude"
        );
        unsafe { mapped.cast::<u32>().write_volatile(84) };
        record(reused.pair(), &source, &back);
        unsafe {
            host.queue
                .ExecuteCommandLists(&[Some(reused.pair().1.cast().unwrap())]);
            host.queue.Signal(&done, 2).unwrap();
        }
        assert!(wait(&done, 2), "reused copy did not finish");
        assert_eq!(
            read(&back),
            84,
            "reused command allocator replayed stale bytes"
        );
    }
}
