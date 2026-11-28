//! Optionally start scripted movement and presented photos on one file signal.
use std::ffi::OsStr;
use std::io;
use std::path::{Component, Path, PathBuf};
use std::sync::{Arc, OnceLock};
use std::time::{Duration, Instant};

use super::host::key_schedule;

pub(super) type Key = (Duration, Duration, u8);

struct Route {
    start: Arc<OnceLock<Instant>>,
    keys: Vec<Key>,
}

pub(super) struct Script {
    boot_start: Instant,
    boot_keys: Vec<Key>,
    route: Option<Route>,
}

impl Script {
    pub(super) fn from_environment() -> Self {
        let boot = std::env::var("VICTORY_KEYS").unwrap_or_default();
        let boot_start = Instant::now();
        let route = std::env::var_os("VICTORY_ROUTE_START_FILE").map(|name| {
            let clock = Arc::new(OnceLock::new());
            let keys = key_schedule(&std::env::var("VICTORY_ROUTE_KEYS").unwrap_or_default());
            let capture = std::env::var_os("VICTORY_CAPTURE").map(PathBuf::from);
            if let Some(path) = capture.as_deref().and_then(|dir| marker_path(dir, &name)) {
                let clock = Arc::clone(&clock);
                let spawn = std::thread::Builder::new().name("capture-route".into()).spawn(move || {
                    let pause = || std::thread::sleep(Duration::from_millis(500));
                    if let Err(error) = wait_for_new_file(&path, pause) {
                        tracing::warn!(%error, path = %path.display(), "camera route marker unavailable");
                        return;
                    }
                    let start = Instant::now();
                    let _ = clock.set(start);
                    tracing::info!(path = %path.display(), boot_ms = start.duration_since(boot_start).as_millis() as u64,
                        setup_us = start.elapsed().as_micros() as u64, "timed camera route started");
                    victory_gpu::start_at_input(start);
                });
                if let Err(error) = spawn {
                    tracing::warn!(%error, "cannot start the camera route watcher");
                }
            } else {
                tracing::warn!("VICTORY_ROUTE_START_FILE needs one filename and a VICTORY_CAPTURE folder in the case directory");
            }
            Route { start: clock, keys }
        });
        if route.is_none() {
            victory_gpu::start_at_input(boot_start);
        }
        Self::new(boot_start, key_schedule(&boot), route)
    }

    fn new(boot_start: Instant, mut boot_keys: Vec<Key>, route: Option<Route>) -> Self {
        if route.is_some() {
            // A boot profile may still contain movement on the old clock.
            boot_keys.retain(|&(_, _, vk)| vk == 0x0d);
        }
        Self {
            boot_start,
            boot_keys,
            route,
        }
    }

    pub(super) fn keys_at(&self, now: Instant) -> Vec<u8> {
        let (start, keys) = self
            .route
            .as_ref()
            .and_then(|route| route.start.get().map(|start| (*start, &route.keys)))
            .unwrap_or((self.boot_start, &self.boot_keys));
        let elapsed = now.saturating_duration_since(start);
        keys.iter()
            .filter(|&&(from, to, _)| (from..to).contains(&elapsed))
            .map(|&(_, _, vk)| vk)
            .collect()
    }
}

fn marker_path(capture: &Path, name: &OsStr) -> Option<PathBuf> {
    let path = Path::new(name);
    if !matches!(path.components().next(), Some(Component::Normal(n)) if n == name) {
        return None;
    }
    Some(capture.parent()?.join(path))
}

fn wait_for_new_file(path: &Path, mut pause: impl FnMut()) -> io::Result<()> {
    let mut armed = false;
    loop {
        match std::fs::metadata(path) {
            Ok(meta) if !meta.is_file() => return Err(io::Error::other("marker must be a file")),
            Ok(_) if armed => return Ok(()),
            Ok(_) => {}
            Err(e) if e.kind() == io::ErrorKind::NotFound => {
                if !armed {
                    tracing::info!(path = %path.display(), "timed camera route waiting for start file");
                    armed = true;
                }
            }
            Err(e) => return Err(e),
        }
        pause();
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn stale_marker_requires_absence_then_creation() {
        let dir = tempfile::tempdir().unwrap();
        let path = marker_path(&dir.path().join("frames"), OsStr::new("go.flag")).unwrap();
        assert_eq!(path, dir.path().join("go.flag"));
        assert!(marker_path(dir.path(), OsStr::new("../go")).is_none());
        std::fs::write(&path, []).unwrap();
        let mut polls = 0;
        wait_for_new_file(&path, || {
            polls += 1;
            match polls {
                1 => std::fs::remove_file(&path).unwrap(),
                2 => std::fs::write(&path, []).unwrap(),
                _ => panic!("missed marker"),
            }
        })
        .unwrap();
        assert_eq!(polls, 2);
    }

    #[test]
    fn route_keys_follow_only_the_accepted_start() {
        let boot = Instant::now();
        let t = |s| boot + Duration::from_secs(s);
        let clock = Arc::new(OnceLock::new());
        let keys = "0-100:Enter,2-3:W";
        let route = Route {
            start: Arc::clone(&clock),
            keys: key_schedule("2-3:L"),
        };
        let script = Script::new(boot, key_schedule(keys), Some(route));
        assert_eq!(script.keys_at(t(2)), [0x0d]);
        clock.set(t(60)).unwrap();
        assert!(script.keys_at(t(61)).is_empty());
        assert_eq!(script.keys_at(t(62)), [b'L']);
        assert!(script.keys_at(t(63)).is_empty());
        let original = Script::new(boot, key_schedule(keys), None);
        assert_eq!(original.keys_at(t(2)), [0x0d, b'W']);
    }
}
