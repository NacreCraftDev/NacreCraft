# Diagnostics

NacreCraft produces four kinds of diagnostic output: session logs, crash reports, runtime traces and timing markers. This page explains where each one goes and how to read it. Error codes have their own pages starting at [Error codes](../Error%20Codes/error-codes.md).

## Session logs

Every run writes a timestamped file:

```text
logs/YYYY-MM-DD_HH-mm-ss.log
```

The console and the file share the same level. The default is `Info`; `--debug` switches both to `Debug` and changes the line format from `time[LEVEL] - text` to a detailed form with milliseconds and source file/line.

At the next startup, older `.log` files in `logs/` are packed into a `.tar.zst` archive. Retention is controlled by `Log.RetentionDays`; archives and raw logs age out under the same rule.

What the startup lines mean:

| Line | Meaning |
| --- | --- |
| `Mod scan finished: N found, ...` | Static scan and dependency solve finished. Injection targets are listed on the same line. |
| `Mod init finished: N loaded, M skipped` | `preLaunch` and `main` ran. Skips include environment and dependency filtering. |
| `Mod injection outcomes: X of Y rules landed` | How many hook rules were actually applied. Non-landed rules are printed one per line with a reason. |
| `The native crash report handler is in place` | The native profiler is attached and accepted the report directory. |
| `[boot] stage <ms>` | Cumulative time at a server startup boundary. Only compiled in `Debug`, `DebugPublish` and test builds. |
| `[init] stage <ms>` | Time spent in the dedicated server initialization stage. Only compiled in `Debug`, `DebugPublish` and test builds. |
| `[bootstrap] registry <ms>` | Per-registry game bootstrap cost. Only compiled in `Debug`, `DebugPublish` and test builds. |
| `Registry data loaded: N elements, M errors` | Result of the data-driven registry pass. Each failed element is a warning line. |
| `Done (X.XXXs)! NacreCraft server ready` | The server finished initial chunk loading and is about to tick. |

A missing `Done` line means the server never reached the running state; the last `[boot]` or `[init]` mark names the stage that stalled.

## Crash reports

All reports land in `crash-reports/`. The file name identifies the producer and the role.

| Producer | File name | Written when |
| --- | --- | --- |
| Managed handler | `crash-YYYY-MM-DD_HH.mm.ss-<role>.txt` | An unhandled exception or an unobserved task exception reaches `CrashHandler`. `<role>` is `server` or `client`. |
| Early guard | `early-<kind>-YYYY-MM-DD_HH.mm.ss.txt` | A fault before the kernel handler is installed. `<kind>` is `unhandled` or `unobserved-task`. |
| Native layer | `native-crash-<stamp>.txt` | A hardware fault (access violation and similar) that managed code cannot survive. |

The managed report includes the exception, the thread, the system report and the loaded module list. It is also what the native error window shows. The native report additionally carries the managed mod snapshot that `NativeModSnapshot.Publish` handed over. On a headless server the window is disabled (`CrashHandler.ErrorWindowEnabled` follows the GUI decision), so only the file is written.

A stack overflow is not a native crash report. It is owned by NCLR: with NCLR the overflow is a catchable `StackOverflowException`; on a stock runtime the CLR terminates the process through its guard page. See [Catchable stack overflow](../NCLR/runtime-stack-overflow.md).

## Runtime traces

`--trace` starts an EventPipe capture before the resource and world work, so the capture covers the whole boot. The file is:

```text
traces/trace-YYYY-MM-DD_HH.mm.ss-nacrecraft.nettrace
```

The reward is CPU samples, GC, loader, JIT, exception, contention and threading events. The runtime provider runs at `Verbose` so allocation ticks are included. Captures are read with the usual .NET trace tools; no elevation is required, unlike ETW.

On a server with `nc-debug-commands=true`, `/debug trace` starts and stops the same recorder at runtime.

## Mod diagnostics

The loader reports per-rule outcomes after the rewrite pass. The important reason strings are:

| Reason | Meaning |
| --- | --- |
| `NoAnchor` | The target method or anchor was not found. Check the type, method and anchor arguments. |
| `ConflictLost` | Another mod claimed the same injection point first. Rule assembly processes mods in id order. |
| `OutOfWindow` | A `RuntimeInject` target was not loaded when injection ran. |
| `SkippedUndecodable` | An annotation argument could not be decoded, so no rule was produced. |
| `target is in no known assembly` | The type name is misspelled, or the rule is for the other side and needs its own `environment`. |

Mod load failures and, under `--debug`, non-landed rules are collected into the failure window before the game starts. A normal launch only interrupts for failed loads, because a stale rule would otherwise show a dialog on every start. The full list is always in the log.

Use `--debug` when diagnosing injection: it logs each rule with its mod, target and replacement, and includes the detail line for a rule that did not land.

## Packet logging

`NACRECRAFT_PACKET_LOG=1` logs every packet sent and received. This is a per-packet line on both paths, so it is expensive and should only be enabled for a short connection.

## Native layer checks

| Log line | Meaning |
| --- | --- |
| `Restarting with the native layer so crash reports and runtime rewrites are available` | The one-time restart is starting. The current process will wait for the child. |
| `Another profiler already holds this process (...)` | A `CORECLR_PROFILER_PATH` was already set, so no restart happens. If it names NacreCraft's native library, that instance is reused; otherwise native crash reports and ReJIT stay off. |
| `The native layer was not found next to the program` | `nacrecraft_native` is missing from the output and `runtimes/<rid>/native`. The game still runs. |
| `The native crash report handler is in place` | The handler accepted the report directory. |

## What to include in a bug report

1. The full session log from `logs/`, not a screenshot of the console.
2. The newest file in `crash-reports/` if the process terminated.
3. The `NacreCraft <version>` line from the top of the log, which identifies the exact build.
4. The mod list printed by `Mod init finished` and any `Mod injection` lines.
5. The launch arguments and the `server.properties`/`options.txt` used, with secrets removed.
6. For a performance or stall report, a `.nettrace` capture and the `[boot]`/`[init]` marks.

See [Configuration](./configuration.md) for the flags and environment variables that produce these files.
