//! A few full-resolution back buffers at seconds on the scripted GameInput clock.
use std::path::{Path, PathBuf};
use std::sync::OnceLock;
use std::sync::atomic::{AtomicUsize, Ordering};
use std::time::{Duration, Instant};

const TOLERANCE: Duration = Duration::from_secs(2);
static SETTING: OnceLock<Option<String>> = OnceLock::new();
static PLAN: OnceLock<Plan> = OnceLock::new();

#[derive(Clone, Copy)]
enum Purpose {
    Benchmark,
    VisualSeries,
}

impl Purpose {
    fn max_shots(self) -> usize {
        match self {
            Self::Benchmark => 12,
            Self::VisualSeries => 200,
        }
    }

    fn pixel_stride(self, source_width: u32) -> u32 {
        match self {
            Self::Benchmark => 1,
            Self::VisualSeries => source_width.div_ceil(1280).max(1),
        }
    }
}

fn setting() -> Option<&'static str> {
    SETTING.get_or_init(|| std::env::var("VICTORY_PRESENT_SHOTS").ok()).as_deref()
}

pub(crate) fn enabled() -> bool {
    setting().is_some()
}

/// Called once with the same instant that starts VICTORY_KEYS.
pub fn start_at_input(start: Instant) {
    let Some(text) = setting() else { return };
    let Some(folder) = std::env::var_os("VICTORY_CAPTURE").map(PathBuf::from) else {
        tracing::warn!("VICTORY_PRESENT_SHOTS needs a VICTORY_CAPTURE folder");
        return;
    };
    let purpose = if crate::switch::on("VICTORY_VISUAL_SERIES") {
        Purpose::VisualSeries
    } else {
        Purpose::Benchmark
    };
    let Some(seconds) = parse(text, purpose) else {
        match purpose {
            Purpose::Benchmark => tracing::warn!("VICTORY_PRESENT_SHOTS requires 1 to 12 increasing whole seconds, at least 3 seconds apart"),
            Purpose::VisualSeries => tracing::warn!("VICTORY_PRESENT_SHOTS requires 1 to 200 increasing whole seconds for a visual series, at least 3 seconds apart"),
        }
        return;
    };
    if let Err(error) = std::fs::create_dir_all(&folder) {
        tracing::warn!(%error, "cannot open the timed present capture folder");
        return;
    }
    tracing::info!(?seconds, setup_us = start.elapsed().as_micros() as u64, "timed back-buffer captures armed on the scripted input clock");
    let _ = PLAN.set(Plan { start, folder, seconds, purpose, next: AtomicUsize::new(0) });
}

fn parse(text: &str, purpose: Purpose) -> Option<Vec<u32>> {
    let mut targets = Vec::new();
    for field in text.split(',') {
        let s: u32 = field.trim().parse().ok()?;
        if targets.len() == purpose.max_shots()
            || targets.last().is_some_and(|&p: &u32| s.saturating_sub(p) < 3)
        {
            return None;
        }
        targets.push(s);
    }
    Some(targets)
}

struct Plan {
    start: Instant,
    folder: PathBuf,
    seconds: Vec<u32>,
    purpose: Purpose,
    next: AtomicUsize,
}

pub(crate) struct Shot<'a> {
    plan: &'a Plan,
    index: usize,
}

impl Plan {
    fn due(&self, elapsed: Duration) -> Option<Shot<'_>> {
        loop {
            let index = self.next.load(Ordering::Relaxed);
            let &sec = self.seconds.get(index)?;
            let late = elapsed.checked_sub(Duration::from_secs(u64::from(sec)))?;
            if late <= TOLERANCE {
                return Some(Shot { plan: self, index });
            }
            if self.next.compare_exchange(index, index + 1, Ordering::Relaxed, Ordering::Relaxed).is_ok() {
                tracing::warn!(seconds = sec, elapsed_ms = elapsed.as_millis() as u64, "timed back-buffer capture missed");
            }
        }
    }
}

pub(crate) fn due() -> Option<Shot<'static>> {
    let plan = PLAN.get()?;
    if plan.next.load(Ordering::Relaxed) == plan.seconds.len() {
        return None;
    }
    plan.due(plan.start.elapsed())
}

impl Shot<'_> {
    pub(crate) fn seconds(&self) -> u32 { self.plan.seconds[self.index] }
    pub(crate) fn folder(&self) -> &Path { &self.plan.folder }
    pub(crate) fn elapsed(&self) -> Duration { self.plan.start.elapsed() }
    pub(crate) fn pixel_stride(&self, source_width: u32) -> u32 {
        self.plan.purpose.pixel_stride(source_width)
    }

    /// Only a successful, on-time DXGI Present can claim this target.
    pub(crate) fn claim(&self, shown: bool, elapsed: Duration) -> bool {
        shown && elapsed <= Duration::from_secs(u64::from(self.seconds())) + TOLERANCE
            && self.plan.next.compare_exchange(self.index, self.index + 1, Ordering::Relaxed, Ordering::Relaxed).is_ok()
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn failed_or_duplicate_presents_do_not_claim_shots() {
        let plan = Plan {
            start: Instant::now(), folder: PathBuf::new(), seconds: vec![10, 15],
            purpose: Purpose::Benchmark, next: AtomicUsize::new(0),
        };
        let at = Duration::from_secs;
        assert!(plan.due(at(9)).is_none());
        let shot = plan.due(at(10)).unwrap();
        assert!(!shot.claim(false, at(10)));
        assert!(!shot.claim(true, at(13)));
        let next = plan.due(at(15)).unwrap();
        assert_eq!(next.seconds(), 15);
        assert!(next.claim(true, at(16)));
        assert!(!next.claim(true, at(16)));
        assert!(plan.due(at(16)).is_none());
    }

    #[test]
    fn schedules_are_small_and_nonoverlapping() {
        assert_eq!(parse("0, 3,9", Purpose::Benchmark), Some(vec![0, 3, 9]));
        for spec in ["", "3,3", "3,5", "7,3", "x", "0,3,6,9,12,15,18,21,24,27,30,33,36"] {
            assert!(parse(spec, Purpose::Benchmark).is_none());
        }
    }

    #[test]
    fn visual_series_allows_longer_schedules_with_bounded_preview_width() {
        let schedule = (0..200).map(|i| (i * 3).to_string()).collect::<Vec<_>>().join(",");
        assert!(parse(&schedule, Purpose::Benchmark).is_none());
        assert_eq!(parse(&schedule, Purpose::VisualSeries).unwrap().len(), 200);
        assert!(parse(&format!("{schedule},600"), Purpose::VisualSeries).is_none());
        assert!(parse("0,2", Purpose::VisualSeries).is_none());
        assert_eq!(Purpose::Benchmark.pixel_stride(3840), 1);
        assert_eq!(Purpose::VisualSeries.pixel_stride(3840), 3);
        assert_eq!(Purpose::VisualSeries.pixel_stride(1280), 1);
    }
}
