# Development workflow

This page covers the build switches, publish layout, native artifact and local checks used while working on the kernel. For the minimal checkout-to-run path, see [Build from source](./getting-started.md).

## Build configurations

| Configuration / property | Effect |
| --- | --- |
| `Debug` | Normal debug build. Defines `NC_DEBUG_LOGS` and carries the conditional timing markers. `Log.Debug` is available in every configuration and is enabled at runtime by `--debug`. |
| `DebugPublish` | Optimized publish configuration. Defines `NC_DEBUG_LOGS` and `DEBUG`, so timing markers are compiled in; on Windows the runtime overlay applies like `Release`. |
| `Release` | Optimized; conditional timing markers are compiled out (`NC_DEBUG_LOGS` undefined). `Log.Debug` stays in the build and `--debug` enables it at runtime. On Windows, the runtime overlay also sets `RuntimeIdentifier=win-x64` and `SelfContained=true` for the start projects. |
| `ReleaseNoMods` | Optimized, `EnableModLoader=false`; the loader assemblies are not referenced and `NC_NO_MODLOADER` removes the bootstrap call. Conditional timing markers stay compiled out; `Log.Debug` remains available under `--debug`. |
| `-p:NcDebugLogs=true/false` | Forces the debug-log conditional on or off independently of the configuration. Test builds default to on. |
| `-p:EnableModLoader=false` | Same loader removal without changing the configuration. |
| `-p:EnableTelemetry=true` | Compiles `NC_TELEMETRY` into the client. Off by default. |
| `-p:NcRuntimeOverlay=false` | Publishes without replacing the CLR. |
| `-p:NcRuntimeZip=<path>` | Uses a local runtime zip instead of downloading it. |
| `-p:NcRuntimeForceDownload=true` | Downloads the runtime package again even when the cached zip exists. |

The solution file is `NacreCraft.slnx`. `NacreCraft.Boot` and `NacreCraft.Logging` are not listed in it but are built transitively and are part of every start project.

## Building

```powershell
dotnet build NacreCraft.slnx -c Debug
dotnet build NacreCraft.ServerStart/NacreCraft.ServerStart.csproj -c Release
dotnet build NacreCraft.ClientStart/NacreCraft.ClientStart.csproj -c Release
dotnet build NacreCraft.ServerStart/NacreCraft.ServerStart.csproj -c DebugPublish
```

`NC_DEBUG_LOGS` controls the conditional timing markers (`Log.DebugInfo`, such as `[boot]`, `[init]`, `[bootstrap]` and `[gen-stage]`). `Debug`, `DebugPublish` and the test project define it; `Release` and `ReleaseNoMods` do not, so those call sites and their format strings are removed by conditional compilation. `Log.Debug` is not conditionally compiled: it stays in every build and is filtered at runtime, so launching any build with `--debug` still prints debug-level logs. The `[boot]`/`[init]`/`[bootstrap]` markers are therefore absent from Release logs.

The start projects have a `BeforeBuild` target that kills a running `NacreCraft.ServerStart.exe` or `NacreCraft.ClientStart.exe` first. This is intentional: a running server keeps its assembly files open, and copying over them would fail. Do not rely on a build while a server is running in another terminal.

### What the build produces

After a successful build of a start project:

```text
bin/<Configuration>/net10.0[/win-x64]/
  NacreCraft.ServerStart.exe / NacreCraft.ClientStart.exe
  NacreCraft.ServerStart.dll / NacreCraft.ClientStart.dll
  *.deps.json, *.runtimeconfig.json
  libs/
    NacreCraft.Boot.dll
    NacreCraft.Logging.dll
    NacreCraft.ModLoader.dll
    NacreCraft.Hook.dll
    NacreCraft.dll
    third-party managed dependencies and Mono.Cecil
  kernel/
    NacreCraft.Game.dll
    NacreCraft.Server.dll / NacreCraft.Client.dll
    NacreCraft.Network.dll
    ... the remaining NacreCraft.*.dll
  runtimes/<rid>/native/nacrecraft_native.dll
```

`NacreCraft.KernelDeploy.targets` moves the managed dependencies into `libs/` and the kernel sub-libraries into `kernel/`, and strips the kernel entries from `<start>.deps.json`. If `kernel/` or `libs/` is missing, the build did not import the targets or the output was copied without them.

A stale `kernel/NacreCraft.Hook.dll` can remain after the keep list changes, because the deploy target does not clean unrelated files. Deleting both `kernel/` and `libs/` and rebuilding is safe; keeping duplicate copies of `Hook` or `ModLoader` in `kernel/` can make stage0 pick an older image.

## Publishing

```powershell
dotnet publish NacreCraft.ServerStart/NacreCraft.ServerStart.csproj -c Release -r win-x64 --self-contained true -o publish-server
dotnet publish NacreCraft.ClientStart/NacreCraft.ClientStart.csproj -c Release -r win-x64 --self-contained true -o publish-client
dotnet publish NacreCraft.ServerStart/NacreCraft.ServerStart.csproj -c DebugPublish -r win-x64 --self-contained true -o publish-server-debug
```

On Windows, `NacreCraft.RuntimeOverlay.targets` downloads the pinned NCLR (NacreCraft.Runtime) zip (default `v10.0.13-nc.3`), extracts it under `obj/nc-runtime/`, and copies the CLR files over the publish directory. It refuses `PublishSingleFile` because the bundle would contain the stock CLR.

The overlay is Windows-x64 only. On other platforms, publish normally; the application uses the installed .NET runtime.

NoModloader publishes (`EnableModLoader=false` or `ReleaseNoMods`) use `NacreCraft.ReadyToRun.targets`: ReadyToRun is enabled for both build and publish, composite mode is used on the stock runtime, and per-assembly ReadyToRun is used when the custom runtime overlay is active. `NacreCraft.KernelDeploy.targets` keeps the composite `.r2r` image beside the entry executable for those NoModloader publishes.

`NacreCraft.Native.targets` copies the native library to `runtimes/<rid>/native/` after build and publish. The Rust artifact must exist under `NacreCraft.Native/out/<rid>/`.

## Building the native layer

```powershell
cd NacreCraft.Native
./build.ps1
./build.ps1 -Target x86_64-pc-windows-msvc
```

The script runs `cargo build --release --target <triple>` and copies the cdylib to `out/<rid>/`. It supports Windows x64, Linux x64/arm64 and macOS x64/arm64. The managed build copies it into the output; a missing artifact only disables the native crash report and ReJIT paths.

## Tests

The development test harness is kept outside the open-source repository. In the public tree, validate changes through normal builds, `pit build --check-only` for mod projects and injection rules, and the runtime diagnostics and isolated-instance workflow on this page.

## Running an isolated instance

Use `--output-dir` to keep a development run away from the repository root:

```powershell
dotnet run --project NacreCraft.ServerStart -c Debug -- --nogui --output-dir D:/nc-dev/server
```

`--output-dir` moves assets, logs, crash reports, worlds, configs and traces. The `Server.Args`/`Client.Args` baseline is still read from the program directory (the build output), not from the overridden root, because the merge happens before the kernel parses `--output-dir`.

Useful development flags:

- `--debug` — debug logs, detailed format, injection diagnostics and the `--agent` path.
- `--trace` — EventPipe capture under `traces/`.
- `--no-restart` — skip the one-time native restart; native crash reports and ReJIT stay off.
- `NC_ASSEMBLY_SEARCH_PATH` — extra directories for the rewriter's Cecil resolver.
- `NC_NATIVE_PATH` — explicit native library path.

## Debugging the loader

- `--debug` logs every rule with its mod, target and replacement.
- `pit build --check-only` validates the manifest, API usage, syntax and injection rules without building.
- `pit build --lint` adds Roslynator rules; `--taint` follows untrusted input to dangerous APIs.
- A rule that does not land is printed with `NoAnchor`, `ConflictLost`, `OutOfWindow`, `OrdinalExceeded`, `ConstantTypeMismatch`, `SignatureMismatch` or `SkippedByBoundary`. See [Diagnostics](../Operating%20NacreCraft/diagnostics.md#mod-diagnostics).

## Debugging the kernel

- The `[boot]`, `[init]` and `[bootstrap]` marks split startup time by stage; they are compiled in only for `Debug`, `DebugPublish` and test builds.
- `[gen-stage]` prints per-chunk-status average/max times every fifty chunks in the same debug-log builds.
- `NACRECRAFT_PACKET_LOG=1` logs every packet on both paths.
- `NACRECRAFT_JIT_LOG` / `NACRECRAFT_JIT_WHITELIST` control the JIT monitor; `NACRECRAFT_GC_LOG` controls GC lines.
- `--trace` captures CPU samples and runtime events for a profiler; no elevation is needed.

## Common pitfalls

| Symptom | Cause |
| --- | --- |
| `kernel/` missing after build | The start project did not import `KernelDeploy.targets`, or the output was copied from a different configuration. |
| Server starts with no mods | Built with `ReleaseNoMods` or `EnableModLoader=false`. |
| `clrjit.dll` or `coreclr.dll` copy fails | A server is still running from that folder. Stop all `NacreCraft.ServerStart` processes first. |
| New server exits with a session lock error | Another server still holds `world/session.lock`; the old process did not exit. |
| Injection says “already loaded early” | A kernel type was touched before mod bootstrap. Check the entry point's `NoInlining` layers. |
| Injection says “target is in no known assembly” | The type name is wrong, or the rule needs an `environment` for the other side. |
| Mod phases run twice | Cold start with the one-time native restart; see [Lifecycle](../Architecture/lifecycle.md#the-one-time-native-restart). |
| Runtime injection does nothing | The native layer is not attached, or the target was not loaded before `ApplyRuntimeInjects`. |

See [Modules and responsibilities](../Architecture/modules.md) for which project should own a change.
