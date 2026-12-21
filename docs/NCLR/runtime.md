# NCLR overview

NCLR is the documentation name for **NacreCraft.Runtime** (the full name is also shortened to **NCR** in some internal notes; this documentation uses NCLR). It is the runtime layer NacreCraft runs on: a fork of [dotnet/runtime](https://github.com/dotnet/runtime) that customizes CoreCLR for the managed environment and Java-Minecraft compatibility requirements of NacreCraft. The fork is not affiliated with or endorsed by the .NET Foundation or Microsoft, and its sources are MIT licensed.

NCLR is applied per application. NacreCraft's self-contained publishes carry the runtime beside the application instead of replacing the system .NET installation.

## What NCLR changes

NCLR keeps the standard CoreCLR execution pipeline - JIT, type loader, garbage collector and managed exception machinery - and changes specific runtime contracts and startup paths:

| Capability | What it provides | Details |
| --- | --- | --- |
| Catchable stack overflow | Deep recursion raises a normal, catchable managed `StackOverflowException` instead of terminating the process. | [Catchable stack overflow](./runtime-stack-overflow.md) |
| Startup static optimization | Optional JSON files read before managed code let the application preconfigure tiering, PGO, JIT hints, precompilation, GC and thread-pool bounds for faster startup and warmup. | [Startup static optimization](./runtime-startup-optimization.md) |

The two capabilities solve different problems, but both exist because stock CoreCLR's defaults are designed for long-running server processes, while NacreCraft includes short-lived, frequently restarted clients and needs Java-Minecraft runtime semantics for specific game mechanics.

## Why NacreCraft needs NCLR

### Catchable stack overflow

Java Minecraft's original update-suppressor mechanism depends on a recursive update path reaching the stack limit and being delivered as a stack overflow that the surrounding game logic can observe and handle. Stock CoreCLR treats a stack overflow as a fatal execution-engine condition: managed handlers cannot run and the process terminates. A C# implementation of Minecraft cannot preserve the original update-suppressor behavior, nor keep a server or client alive after a runaway update or recursion chain, unless the runtime exposes stack overflow as a catchable managed exception. NCLR raises a preallocated `StackOverflowException` and runs the catch handler on the catcher's own stack, matching the JVM behavior Java Minecraft expects. See [Catchable stack overflow](./runtime-stack-overflow.md) for the mechanism and limits.

### Startup static optimization

CoreCLR normally waits for runtime signals before optimizing aggressively: tiered compilation starts methods in a quick Tier 0 form and promotes them after call-count thresholds and an initial delay; dynamic PGO needs a running instrumented tier to collect block and type profiles; OSR counters, GC tuning and thread-pool limits also adapt over time. A NacreCraft client often lives for a short time and is restarted frequently, and the startup work that matters (registry and data loading, world/chunk setup, network handling, rendering setup and gameplay hot paths) may finish before those signals accumulate. NCLR can read optional JSON files during CLR startup, before any managed code runs, and use them to preconfigure the decisions the runtime would otherwise make later: tiering weights, PGO influence, static JIT hints, background precompilation, GC settings and thread-pool bounds. The hints are startup-time guidance; dynamic or ReadyToRun PGO data takes precedence once available so long-running processes are not locked to static guesses. See [Startup static optimization](./runtime-startup-optimization.md) for the design, files, implementation and diagnostics.

## Platform support and packaging

- Catchable stack overflow is implemented for **Windows x64** and **Linux x64** in NCLR. The assembly pieces for macOS and arm64 are not ported.
- NCLR is a CoreCLR build: an application runs on it when its publish directory contains the NCLR runtime files and the NCLR `System.Private.CoreLib.dll`. The system-wide .NET installation is not modified.
- In NacreCraft's build, `NacreCraft.RuntimeOverlay.targets` makes a Windows Release publish self-contained for `win-x64` and replaces the stock CLR with the configured NCLR runtime package. It refuses `PublishSingleFile` because the CLR would be inside the bundle. `-p:NcRuntimeOverlay=false` publishes without the overlay. On other platforms a matching NCLR build can be overlaid into a self-contained publish in the same way as described below.
- The NCLR source repository, full change list and release artifacts live at [NacreCraft.Runtime](https://github.com/NacreCraftDev/NacreCraft.Runtime).

## Building NCLR

From the NCLR repository root.

On Windows:

```bat
build.cmd -subset clr -configuration Release
```

On Linux x64:

```bash
./build.sh clr.runtime+clr.corelib -c Release -arch x64
```

The CLR output is written to `artifacts/bin/coreclr/windows.x64.Release` on Windows or `artifacts/bin/coreclr/linux.x64.Release` on Linux. The build scripts handle native-toolchain path issues such as repository paths containing `#`.

## Using an NCLR build

A CoreCLR build contains the runtime and `System.Private.CoreLib`, not the rest of the base class library. Publish the application self-contained and replace the runtime files in the publish folder:

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:RuntimeFrameworkVersion=10.0.13 -o publish

$runtime = "<repo>\artifacts\bin\coreclr\windows.x64.Release"
$files = @(
    "coreclr.dll", "clrjit.dll", "clrjit_win_x64_x64.dll",
    "System.Private.CoreLib.dll", "clrgc.dll", "clrgcexp.dll",
    "clretwrc.dll", "mscorrc.dll", "mscordaccore.dll",
    "mscordbi.dll", "createdump.exe"
)
$files | ForEach-Object {
    Copy-Item (Join-Path $runtime $_) (Join-Path publish $_) -Force
}
```

On Linux x64, copy the equivalent `libcoreclr.so`, `libclrjit.so`, `libclrgc.so`, `libclrgcexp.so` and `IL/System.Private.CoreLib.dll` into the self-contained publish folder.

The `NacreCraft.ServerStart` and `NacreCraft.ClientStart` Release publishes do this automatically on Windows: they publish self-contained for `win-x64`, download the package for the configured `NcRuntimeReleaseTag`, and copy it over the publish directory. The package is cached under `obj/`; pass `-p:NcRuntimeZip=<path>` to use a local zip, or `-p:NcRuntimeOverlay=false` to publish without the custom runtime.

A self-contained application loads the CLR and CoreLib from its own folder, so framework-dependent applications and the system .NET installation keep using the stock runtime. The build is currently validated on top of the 10.0.13 base class library.

## Limits

- Catchable stack overflow covers Windows x64 and Linux x64; the assembly pieces have no macOS or arm64 port yet.
- The prologue check covers managed root frames with a fixed frame. `localloc` frames are not checked separately, and a stack overflow in native code still takes the CLR's fatal guard-page path.
- Debugger, profiler and thread-pool interactions with catchable stack overflow have not been fully validated.
- Startup static hints are optional guesses and must be validated for the target application; see the limits in [Startup static optimization](./runtime-startup-optimization.md).
- NCLR is applied per application. The system-wide .NET installation is not replaced.

The source repository, full change list and build instructions are in [NacreCraft.Runtime](https://github.com/NacreCraftDev/NacreCraft.Runtime).
