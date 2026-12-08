//! Native crash reporting for the faults managed code cannot report
//!
//! .NET treats a hardware fault as a corrupted state: it ends the process without dispatching a managed event, so the
//! managed crash handler never runs and no ordinary report exists for that run. This module installs the first-chance
//! exception handler that writes the native report for access violations.
//!
//! Stack overflow is deliberately not handled here. Overflow capture now belongs to the runtime's own stack guard (the
//! modified CLR in NacreCraft.Runtime): a second handler in front of it would only compete for the same first-chance
//! exception. This component observes access violations and hands control back unchanged.

use crate::{crash, report};
use std::ffi::c_void;
use std::path::PathBuf;
use std::sync::atomic::{AtomicBool, AtomicPtr, Ordering};

/// Name recorded as the module that produced a report
pub const MODULE_NAME: &str = "NacreCraft.Native";

/// EXCEPTION_CONTINUE_SEARCH hands the exception back so the runtime can finish handling it
pub const CONTINUE_SEARCH: i32 = 0;

#[repr(C)]
pub struct ExceptionRecord {
    pub code: u32,
    pub flags: u32,
    pub record: *mut ExceptionRecord,
    pub address: *mut c_void,
    pub number_parameters: u32,
    pub information: [usize; 15],
}

#[repr(C)]
pub struct ExceptionPointers {
    pub record: *mut ExceptionRecord,
    pub context: *mut c_void,
}

type VectoredHandler = unsafe extern "system" fn(*mut ExceptionPointers) -> i32;

#[cfg(windows)]
extern "system" {
    fn AddVectoredExceptionHandler(first: u32, handler: VectoredHandler) -> *mut c_void;
    fn RemoveVectoredExceptionHandler(handle: *mut c_void) -> u32;
}

static HANDLER: AtomicPtr<c_void> = AtomicPtr::new(std::ptr::null_mut());

/// Only one report per process: a second fault while the first report is being written would recurse
static REPORTED: AtomicBool = AtomicBool::new(false);

/// install puts the crash handler in front of the runtime's own exception handling
pub fn install() -> Result<(), String> {
    #[cfg(target_os = "linux")]
    {
        return crate::signals::install();
    }

    #[cfg(windows)]
    {
        if !HANDLER.load(Ordering::SeqCst).is_null() {
            return Err("already installed".to_string());
        }

        // First in the chain, so this runs before the runtime gets a chance to end the process
        let handle = unsafe { AddVectoredExceptionHandler(1, handle_exception) };
        if handle.is_null() {
            return Err("AddVectoredExceptionHandler returned null".to_string());
        }

        HANDLER.store(handle, Ordering::SeqCst);
        Ok(())
    }

    #[cfg(not(any(windows, target_os = "linux")))]
    {
        Err("crash reporting is not implemented on this platform".to_string())
    }
}

/// uninstall removes the handler again, used when the runtime is shutting down
pub fn uninstall() {
    #[cfg(target_os = "linux")]
    {
        crate::signals::uninstall();
    }

    #[cfg(windows)]
    {
        let handle = HANDLER.swap(std::ptr::null_mut(), Ordering::SeqCst);
        if !handle.is_null() {
            unsafe { RemoveVectoredExceptionHandler(handle) };
        }
    }
}

/// set_report_directory records where reports belong
/// The managed side calls this at startup so the report follows an output directory override
pub fn set_report_directory(directory: PathBuf) {
    report::set_directory(directory);
}

#[cfg(windows)]
unsafe extern "system" fn handle_exception(exception: *mut ExceptionPointers) -> i32 {
    if exception.is_null() {
        return CONTINUE_SEARCH;
    }

    let record = (*exception).record;
    if record.is_null() {
        return CONTINUE_SEARCH;
    }

    let code = (*record).code;

    // A null dereference reaches here as a hardware fault before the runtime turns it into a managed
    // NullReferenceException. Reporting it would leave a crash report and a shutdown banner behind every ordinary null
    // bug, and the process would carry on as if nothing happened.
    if code == 0xC000_0005 {
        let accessed = (*record).information.get(1).copied().unwrap_or(0);
        if accessed < 0x1_0000 {
            return CONTINUE_SEARCH;
        }
    }

    // Stack overflow belongs to the runtime's stack guard in the modified CLR; leave the exception to it
    if code == 0xC000_00FD {
        return CONTINUE_SEARCH;
    }

    // Everything else the managed side cannot survive goes to the crash component
    if !crash::handles(code) {
        return CONTINUE_SEARCH;
    }

    if REPORTED.swap(true, Ordering::SeqCst) {
        return CONTINUE_SEARCH;
    }

    crash::handle(record, (*exception).context)
}
