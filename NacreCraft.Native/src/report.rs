//! The report written when the process is already past the point where managed code can run
//!
//! A hardware fault leaves nothing managed available, so this produces a short plain text file saying what happened
//! and where. It is deliberately brief: whatever stack Windows keeps in reserve has to cover writing it.

use crate::logging;
use std::fs::OpenOptions;
use std::io::Write;
use std::path::PathBuf;
use std::sync::OnceLock;
use std::time::{SystemTime, UNIX_EPOCH};

static REPORT_DIRECTORY: OnceLock<PathBuf> = OnceLock::new();

/// set_directory records where reports belong
/// The managed side calls this at startup so the report follows an output directory override
pub fn set_directory(directory: PathBuf) {
    let _ = REPORT_DIRECTORY.set(directory);
}

/// directory is the configured report location, or crash-reports next to the executable when none was set
fn directory() -> PathBuf {
    REPORT_DIRECTORY
        .get()
        .cloned()
        .or_else(|| logging::program_directory().map(|path| path.join("crash-reports")))
        .unwrap_or_else(|| PathBuf::from("crash-reports"))
}

/// unix_stamp is the seconds-since-epoch value shared by every native report name
pub fn unix_stamp() -> u64 {
    SystemTime::now()
        .duration_since(UNIX_EPOCH)
        .map(|elapsed| elapsed.as_secs())
        .unwrap_or(0)
}

/// native_crash_path is where a hardware fault report belongs
/// The directory is created here because this runs on the crash path and nothing else is in a position to prepare it
pub fn native_crash_path(stamp: u64) -> PathBuf {
    let directory = directory();
    let _ = std::fs::create_dir_all(&directory);
    directory.join(format!("native-crash-{stamp}.txt"))
}

/// write_native_crash drops a report the vectored handler already formatted
/// Formatting stays on the caller's side: this component only knows where reports go
pub fn write_native_crash(path: &std::path::Path, text: &str) {
    if let Ok(mut file) = OpenOptions::new().create(true).truncate(true).write(true).open(path) {
        let _ = file.write_all(text.as_bytes());
        let _ = file.flush();
    }
}

