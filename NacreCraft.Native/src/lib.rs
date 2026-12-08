//! NacreCraft native layer
//!
//! The CLR loads this library as a profiler when the CORECLR_* environment variables are set, which happens before any
//! managed code in the process runs. Nothing injects it: the managed side writes the variables and starts the process
//! again, and the runtime picks the library up from there.
//!
//! Modules:
//! - `crash`: the component that records a hardware fault managed code cannot survive
//! - `il`: IL parsing and encoding, used by the rewrite engine
//! - `logging`: the single diagnostic file every part of the layer writes to
//! - `rejit`: the runtime rewrite engine, driven by the managed side
//! - `report`: the report produced once managed code can no longer run
//! - `stack`: the first-chance handler that writes native reports for access violations
//! - `system`: the startup fingerprint carried into a native crash report

mod crash;
mod icon;
mod il;
mod logging;
mod rejit;
mod report;
#[cfg(target_os = "linux")]
mod signals;
mod stack;
mod system;
mod ui;

use std::ffi::{c_char, c_void, CStr};
use std::path::PathBuf;
use std::sync::atomic::{AtomicBool, AtomicU8, AtomicU64, AtomicUsize, Ordering};
use std::collections::HashSet;
use std::sync::{Mutex, OnceLock};

static STARTED: AtomicBool = AtomicBool::new(false);

//Module names already reported, so each one only lands in the log once
static SEEN_MODULES: OnceLock<Mutex<HashSet<String>>> = OnceLock::new();

//A crash-safe copy of the assembly names, so a report written while the process is dying can still say which mods and
//kernel assemblies were in play. The log has the same list, but a log the user has to find is worth less than the line
//sitting next to the fault.
//
//The names are ASCII from the shell and are written once per module. The length is published last, so a reader that
//sees it knows the bytes behind it are complete; no lock is taken on the crash path because the writing thread could
//be the one that faulted.
const SEEN_MODULE_LIMIT: usize = 256;
const SEEN_NAME_BYTES: usize = 64;
const SEEN_NAME_WORDS: usize = SEEN_NAME_BYTES / 8;

static SEEN_NAMES: [AtomicU64; SEEN_MODULE_LIMIT * SEEN_NAME_WORDS] =
    [const { AtomicU64::new(0) }; SEEN_MODULE_LIMIT * SEEN_NAME_WORDS];
static SEEN_NAME_LEN: [AtomicU8; SEEN_MODULE_LIMIT] = [const { AtomicU8::new(0) }; SEEN_MODULE_LIMIT];
static SEEN_ECOSYSTEM: [AtomicU8; SEEN_MODULE_LIMIT] = [const { AtomicU8::new(0) }; SEEN_MODULE_LIMIT];
static SEEN_ORDER: AtomicUsize = AtomicUsize::new(0);

//The managed side's own mod list, if it handed one over. The server runs without the mod loader, so its "mod list" is
//the assembly list above; the client loads real mods and can call ncn_set_mod_snapshot with their ids and versions.
const MOD_SNAPSHOT_BYTES: usize = 16 * 1024;
static MOD_SNAPSHOT: [AtomicU8; MOD_SNAPSHOT_BYTES] = [const { AtomicU8::new(0) }; MOD_SNAPSHOT_BYTES];
static MOD_SNAPSHOT_LEN: AtomicUsize = AtomicUsize::new(0);

/// ncn_on_initialize runs on the profiling thread before any managed code
/// It is the earliest point this layer gets control, so everything is installed from here
#[no_mangle]
pub extern "C" fn ncn_on_initialize(_profiler_info_unknown: *mut c_void) -> i32 {
    if STARTED.swap(true, Ordering::SeqCst) {
        logging::write("initialize called twice, ignoring the repeat");
        return 0;
    }

    logging::write(&format!(
        "{} initializing, pid {}",
        stack::MODULE_NAME,
        std::process::id()
    ));

    // Collected here rather than on the crash path: reading versions loads libraries and faults there would be fatal
    system::capture();

    // The handler is deliberately not installed here
    // Vectored handlers run newest first, and the runtime registers its own while it starts up, so a handler put in
    // place this early would sit behind it; waiting until the managed side asks for the callback puts this one first

    // The rewrite fulfil thread is the opposite case and may start now: it waits for its own thread to be registered
    // with the runtime before it touches anything
    rejit::start_worker();
    0
}

/// ncn_on_shutdown runs while the runtime is going down
#[no_mangle]
pub extern "C" fn ncn_on_shutdown() {
    logging::write("shutting down");
    stack::uninstall();
}

/// ncn_on_module_seen records one assembly the runtime loaded, logged once each
/// The flag carries whether the assembly references this ecosystem, which is the only mod-related fact the native layer
/// can read without the managed mod loader; the crash report uses it to separate kernel and mod assemblies from
/// unrelated libraries.
#[no_mangle]
pub unsafe extern "C" fn ncn_on_module_seen(simple_name: *const c_char, ecosystem_reference: bool) {
    if simple_name.is_null() {
        return;
    }

    let Ok(name) = CStr::from_ptr(simple_name).to_str() else {
        return;
    };

    if name.is_empty() {
        return;
    }

    let seen = SEEN_MODULES.get_or_init(|| Mutex::new(HashSet::new()));
    let mut seen = match seen.lock() {
        Ok(guard) => guard,
        Err(_) => return,
    };

    if !seen.insert(name.to_string()) {
        return;
    }

    let verdict = if ecosystem_reference { "ecosystem" } else { "other" };
    logging::write(&format!("module {name}: {verdict}"));
    record_seen_module(name, ecosystem_reference);
}

/// record_seen_module copies one assembly name into the crash-safe list
fn record_seen_module(name: &str, ecosystem: bool) {
    let index = SEEN_ORDER.fetch_add(1, Ordering::Relaxed);
    if index >= SEEN_MODULE_LIMIT {
        return;
    }

    let bytes = name.as_bytes();
    let length = bytes.len().min(SEEN_NAME_BYTES);
    for word in 0..SEEN_NAME_WORDS {
        let start = word * 8;
        let mut lane = [0u8; 8];
        if start < length {
            let end = (start + 8).min(length);
            lane[..end - start].copy_from_slice(&bytes[start..end]);
        }
        SEEN_NAMES[index * SEEN_NAME_WORDS + word].store(u64::from_le_bytes(lane), Ordering::Relaxed);
    }

    SEEN_ECOSYSTEM[index].store(ecosystem as u8, Ordering::Relaxed);
    //Published last: a crash report never walks a name that is still being written
    SEEN_NAME_LEN[index].store(length as u8, Ordering::Release);
}

/// seen_modules copies the assembly names the runtime loaded, in load order
/// The flag is whether the assembly references this ecosystem, the only mod-related fact the native layer can read
pub fn seen_modules() -> Vec<(String, bool)> {
    let count = SEEN_ORDER.load(Ordering::Acquire).min(SEEN_MODULE_LIMIT);
    let mut modules = Vec::with_capacity(count);

    for index in 0..count {
        let length = (SEEN_NAME_LEN[index].load(Ordering::Acquire) as usize).min(SEEN_NAME_BYTES);
        if length == 0 {
            continue;
        }

        let mut bytes = Vec::with_capacity(length);
        for word in 0..SEEN_NAME_WORDS {
            let lane = SEEN_NAMES[index * SEEN_NAME_WORDS + word]
                .load(Ordering::Relaxed)
                .to_le_bytes();
            let take = length.saturating_sub(word * 8).min(8);
            bytes.extend_from_slice(&lane[..take]);
            if take < 8 {
                break;
            }
        }

        modules.push((
            String::from_utf8_lossy(&bytes).into_owned(),
            SEEN_ECOSYSTEM[index].load(Ordering::Relaxed) != 0,
        ));
    }

    modules
}

/// ncn_install_crash_handler takes the directory native crash reports belong in
///
/// The path arrives as UTF-8 bytes. The handler is installed here rather than at profiler startup because vectored
/// handlers run newest first and the runtime registers its own while it starts; the managed side calls this late
/// enough to end up in front. Stack overflow is left to the runtime's own guard, so this handler only reports the
/// access violations that end the process without a managed event.
#[no_mangle]
pub unsafe extern "C" fn ncn_install_crash_handler(report_directory: *const u8, length: usize) -> i32 {
    if report_directory.is_null() || length == 0 {
        return -1;
    }

    let bytes = std::slice::from_raw_parts(report_directory, length);
    let directory = match std::str::from_utf8(bytes) {
        Ok(text) => PathBuf::from(text),
        Err(_) => return -2,
    };

    stack::set_report_directory(directory);

    match stack::install() {
        Ok(()) => {
            logging::write("crash report handler installed");
            0
        }
        Err(message) => {
            logging::write(&format!("crash report handler not installed: {message}"));
            -3
        }
    }
}

/// ncn_set_product_info records the version line the managed side reports
/// It arrives as UTF-8 bytes; a missing call only leaves the native report without the version block
#[no_mangle]
pub unsafe extern "C" fn ncn_set_product_info(line: *const u8, length: usize) {
    if line.is_null() || length == 0 {
        return;
    }

    let bytes = std::slice::from_raw_parts(line, length);
    if let Ok(text) = std::str::from_utf8(bytes) {
        system::set_product(text.to_string());
    }
}

/// ncn_set_mod_snapshot takes the managed mod list as UTF-8 text, one line per mod
///
/// Both the client and the server load mods by default (`EnableModLoader` defaults to true), and the loader publishes
/// its solved set right after initialization. A build with `-p:EnableModLoader=false` or `ReleaseNoMods` has no loader
/// and leaves this unset, which is when the assembly list is the only mod-related source left. The text is kept
/// verbatim and copied into the next crash report, so a failure can be read against the exact mod set that produced it.
#[no_mangle]
pub unsafe extern "C" fn ncn_set_mod_snapshot(text: *const u8, length: usize) -> i32 {
    if text.is_null() || length == 0 {
        return -1;
    }

    let length = length.min(MOD_SNAPSHOT_BYTES - 1);
    let bytes = std::slice::from_raw_parts(text, length);
    for (index, byte) in bytes.iter().enumerate() {
        MOD_SNAPSHOT[index].store(*byte, Ordering::Relaxed);
    }
    //Published last, like the assembly names: the report never reads a half written line
    MOD_SNAPSHOT_LEN.store(length, Ordering::Release);

    logging::write(&format!("mod snapshot recorded, {length} bytes"));
    0
}

/// mod_snapshot copies the text the managed side handed over, None when it never called in
pub fn mod_snapshot() -> Option<String> {
    let length = MOD_SNAPSHOT_LEN.load(Ordering::Acquire).min(MOD_SNAPSHOT_BYTES - 1);
    if length == 0 {
        return None;
    }

    let mut bytes = Vec::with_capacity(length);
    for index in 0..length {
        bytes.push(MOD_SNAPSHOT[index].load(Ordering::Relaxed));
    }
    Some(String::from_utf8_lossy(&bytes).into_owned())
}

/// ReportWindowRequest is the layout the managed side fills in
/// Every string arrives as UTF-8 bytes plus its length, and the field order has to stay in step with the C# struct
/// Body carries the text to show directly; report_path carries a file to read it from. A caller supplies one of them,
/// so a failure that never wrote a report can still come up in the window
#[repr(C)]
pub struct ReportWindowRequest {
    pub title: *const u8,
    pub title_length: usize,
    pub summary: *const u8,
    pub summary_length: usize,
    pub body: *const u8,
    pub body_length: usize,
    pub report_path: *const u8,
    pub report_path_length: usize,
    pub label_open_folder: *const u8,
    pub label_open_folder_length: usize,
    pub label_copy: *const u8,
    pub label_copy_length: usize,
    pub label_copied: *const u8,
    pub label_copied_length: usize,
    pub label_close: *const u8,
    pub label_close_length: usize,
    pub blocking: u8,
}

/// read_utf8 copies one string out of a request
unsafe fn read_utf8(pointer: *const u8, length: usize) -> Result<String, i32> {
    if length == 0 {
        return Ok(String::new());
    }
    if pointer.is_null() {
        return Err(-2);
    }

    let bytes = std::slice::from_raw_parts(pointer, length);
    std::str::from_utf8(bytes).map(str::to_owned).map_err(|_| -3)
}

/// ncn_show_report_window puts the error window up for one report
///
/// Returns 0 once the request was taken. With blocking set it returns after the user closes the window; that wait also
/// ends when the window thread gives the request up, so a window that cannot be drawn never keeps the process from
/// shutting down. Any non-zero result means the caller should carry on with the report on disk alone
#[no_mangle]
pub unsafe extern "C" fn ncn_show_report_window(request: *const ReportWindowRequest) -> i32 {
    if request.is_null() {
        return -1;
    }

    let request = &*request;

    let title = match read_utf8(request.title, request.title_length) {
        Ok(value) => value,
        Err(code) => return code,
    };
    let summary = match read_utf8(request.summary, request.summary_length) {
        Ok(value) => value,
        Err(code) => return code,
    };
    let body = match read_utf8(request.body, request.body_length) {
        Ok(value) => value,
        Err(code) => return code,
    };
    let report_path = match read_utf8(request.report_path, request.report_path_length) {
        Ok(value) => value,
        Err(code) => return code,
    };
    let label_open_folder = match read_utf8(request.label_open_folder, request.label_open_folder_length) {
        Ok(value) => value,
        Err(code) => return code,
    };
    let label_copy = match read_utf8(request.label_copy, request.label_copy_length) {
        Ok(value) => value,
        Err(code) => return code,
    };
    let label_copied = match read_utf8(request.label_copied, request.label_copied_length) {
        Ok(value) => value,
        Err(code) => return code,
    };
    let label_close = match read_utf8(request.label_close, request.label_close_length) {
        Ok(value) => value,
        Err(code) => return code,
    };

    // The sender handed to the window comes back through the channel when the window is done with it; it is also
    // dropped when the request never gets shown, which is what keeps a failed window from blocking the caller forever
    let (done, waiting) = if request.blocking != 0 {
        let (sender, receiver) = std::sync::mpsc::channel::<()>();
        (Some(sender), Some(receiver))
    } else {
        (None, None)
    };

    // An empty field means the caller did not supply it: a body to draw as-is, or a report file to read
    let body = if body.is_empty() { None } else { Some(body) };
    let report_path = if report_path.is_empty() {
        None
    } else {
        Some(PathBuf::from(report_path))
    };

    let code = ui::show(ui::Request {
        title,
        summary,
        body,
        report_path,
        label_open_folder,
        label_copy,
        label_copied,
        label_close,
        done,
    });

    if code != 0 {
        return code;
    }

    match waiting {
        Some(receiver) => match receiver.recv() {
            Ok(()) => 0,
            Err(_) => -5,
        },
        None => 0,
    }
}

// The runtime looks these two up by name when it loads the library as a profiler
// They forward into the C++ shell, which is the only side that can build the COM objects the runtime asks for
extern "system" {
    fn ncn_com_get_class_object(rclsid: *const c_void, riid: *const c_void, ppv_object: *mut *mut c_void) -> i32;
    fn ncn_com_can_unload_now() -> i32;
}

#[no_mangle]
pub unsafe extern "system" fn DllGetClassObject(
    rclsid: *const c_void,
    riid: *const c_void,
    ppv_object: *mut *mut c_void,
) -> i32 {
    ncn_com_get_class_object(rclsid, riid, ppv_object)
}

#[no_mangle]
pub unsafe extern "system" fn DllCanUnloadNow() -> i32 {
    ncn_com_can_unload_now()
}
