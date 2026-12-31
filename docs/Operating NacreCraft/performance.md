# Performance

NacreCraft ships its own measurement paths instead of relying on a JVM profiler. This page lists what to enable, what each output means, how the process uses threads and memory, and how to benchmark a change without fooling yourself.

## Measurement tools

| Tool | Switch | Output |
| --- | --- | --- |
| `/perf start` / `/perf stop` | permission level 4 | Interval CPU time, managed allocation, Gen0/Gen1/Gen2 counts, and the tick-stage table. |
| `[boot]` marks | `Debug` / `DebugPublish` | Cumulative server startup time at each stage boundary. Compiled out of `Release` and `ReleaseNoMods`. |
| `[init]` marks | `Debug` / `DebugPublish` | Time spent in each `DedicatedServer.InitServer` stage. Compiled out of `Release` and `ReleaseNoMods`. |
| `[bootstrap]` lines | `Debug` / `DebugPublish` | Per-registry game bootstrap cost. Compiled out of `Release` and `ReleaseNoMods`. |
| `[gen]` line | every 600 ticks | Chunk generation counters: generating, waiting, gate free slots, completed delta, loaded chunks, pending light, holders. |
| `[gen-stage]` line | every 50 generated chunks | Per chunk-status average/max milliseconds. `Debug` / `DebugPublish` only. |
| `--trace` | startup flag | EventPipe capture with CPU samples, GC, JIT, loader, exceptions, contention and threading. |
| `/debug trace` | `nc-debug-commands=true` | Starts/stops the same EventPipe recorder at runtime. |
| GC/JIT monitors | on by default | Per-GC and per-method debug lines, plus the GUI memory graph dots. |

`/perf` is the quickest server-side measurement. It records `Process.TotalProcessorTime`, `GC.GetTotalAllocatedBytes()` and collection counts at `start`, then prints the deltas and the stage table at `stop`. The stage table is the same data as `TickStageProfiler`, averaged per tick over the interval.

## Tick-stage table

`TickStageProfiler` is off until `/perf start`. When enabled, each stage records a timestamp pair; `EndTick` increments the tick count. `Report` prints microseconds per tick and a share of the tick body. Example shape (numbers vary by run):

```text
tick stage time, 600 tick average, in microseconds
  TickTotal          <total>  100.0%
  Console            <value>    <share>%
  Connections        <value>    <share>%
  ...
  parts total        <value>    <share>%
```

`TickTotal` is the whole `Tick` body. `parts total` excludes nested stages (the chunk-sender and entity-tracker breakdowns) so the percentages do not add the same work twice. A large gap between `TickTotal` and `parts total` means time is spent outside the instrumented sections.

The stage names map one to one to `DedicatedServer.Tick`: console, connections, clock, block ticks, fluid ticks, level tick, block-update flush, random ticks, block events, light, block entities, players, debug players, entity tracking and autosave. The chunk-sender and entity-tracker breakdowns are temporary instrumentation and are marked nested.

## Traces

`--trace` starts an EventPipe session before assets and world work, so the capture covers boot. The file is `traces/trace-<time>-nacrecraft.nettrace`.

Providers:

- `Microsoft-Windows-DotNETRuntime` at `Verbose` with the default keyword set: GC, loader, JIT, exceptions, contention, threading, JIT mapping and app-domain counters.
- `Microsoft-DotNETCore-SampleProfiler` at `Informational` for CPU samples.

The runtime provider is pinned at `Verbose` because allocation ticks are `Verbose` events; at `Informational` the capture has no allocation data. The cost is a larger file and more runtime work while recording. Use `dotnet-trace`, PerfView or another `.nettrace` reader to inspect it. No elevation is required, unlike ETW.

On a server with `nc-debug-commands=true`, `/debug trace` starts and stops the same recorder. The client has `--trace` and `ClientProfiler`.

## Allocation and GC

`/perf` reports managed allocation and collection counts for the interval. That is enough to tell whether a change increased allocation; it does not say where.

For attribution, use the trace. Allocation ticks carry the type name but no stack, so the trace tells you what grows, and the `[gen-stage]`/`[boot]` marks tell you when. The chunk status stages are the usual place to look: `ChunkStatusProcessor` records per-stage wall time and prints `[gen-stage]` every fifty chunks.

The build does not set `ServerGarbageCollection`. Unless the host environment overrides it, the process uses workstation GC. `SystemReport` records the actual mode (`GC mode: server/workstation`) and latency mode in the crash report and system dump. For a production server, setting server GC through the runtime configuration or environment is a host decision, not something the kernel forces.

## Threads

| Pool / thread | Size | Work |
| --- | --- | --- |
| `WorkerPools.Cpu` | `ProcessorCount - 1`, at least 1 | Chunk status stages, CPU-bound parallel work. |
| `WorkerPools.Io` | `ProcessorCount / 2`, clamped 2–8 | Socket writes and region reads. |
| Chunk generate gate | `ProcessorCount - 2`, at least 1 | Concurrent chunk generation. |
| Light worker | one dedicated thread | Light propagation queue. |
| Connection read threads | one per connection | Blocking reads and packet decoding. |
| Server main thread | one | Tick loop, play-phase packet handling, commands. |
| Autosave tasks | one task per dimension | Background region writes after the main-thread snapshot. |

`max.bg.threads` caps the shared executor thread count (1–255). The pools are sized from the core count, so a container with a low CPU quota should set the quota or the environment explicitly rather than assuming the host's core count.

## Known costs

- **Chunk generation** is the largest variable cost. The `[gen]` line shows whether the gate is saturated and how many chunks wait. `[gen-stage]` splits the cost by status; biome sampling, noise fill and feature decoration dominate.
- **Chunk sending** is part of the player tick. The nested stage breakdown reports scan, preparation, light payload and send separately. A player crossing chunk borders pays it continuously.
- **Entity tracking** scans nearby entities per player per tick. The diagnostic line reports candidates, visible entities, packet count and per-packet-kind counts.
- **Registry decode** is parallel at startup and measured by the `Registry data timing scan/parse/decode` line. Startup cost grows with the data pack, not the player count.
- **Autosave** snapshots chunks on the main thread. The write is background, but the NBT serialization is not; a large world pays it every 6000 ticks.

## Tuning

Server side:

- `view-distance` and `simulation-distance` are the main cost knobs. View distance controls the loading ring; simulation distance controls ticking, entities and random ticks.
- `network-compression-threshold` trades CPU for bandwidth. `-1` disables compression; the default is 256.
- `sync-chunk-writes` forces write-through region writes. Turning it off can improve throughput at the cost of durability on a crash.
- `region-file-compression` selects `deflate`, `gzip`, `none` or `lz4`. `lz4` trades disk size for CPU.
- `max-tick-time` is a watchdog threshold, not a performance setting. Raising it only delays the crash report.
- `/tick freeze` and `/tick step` stop world advancement while leaving connections and chunk scheduling alive, which is useful when measuring non-world work.

Client side:

- `renderDistance` in `options.txt` controls terrain work; `enableVsync` caps the frame rate.
- `NC_PRECHECK_PIPELINES=1` compiles every pipeline and shader pair at startup, which is a validation switch, not a performance one.
- `--nogui` runs the headless loop and skips the Vulkan pipeline.

Runtime startup hints are a separate tuning layer from gameplay options: NCLR can preconfigure tiering weights, PGO weights, JIT hints, precompilation, GC and thread-pool bounds from JSON files read before managed code. See [Startup static optimization](../NCLR/runtime-startup-optimization.md).

## Benchmarking

A useful comparison needs all of these:

1. A fixed seed (`level-seed`) and the same jar and data pack.
2. A fresh `--output-dir` per run, so the world is generated from the same state.
3. A warmup long enough to leave startup and first-chunk generation.
4. The same player position and movement pattern.
5. Rotated order between variants, so cache and thermal state do not favor one.
6. Medians over several runs, not a single sample.
7. The same build configuration, runtime overlay and native layer state.

For server steady-state work, measure after `Done` and exclude `[boot]`/`[init]`. For world generation, measure `[gen]` deltas and `[gen-stage]` over the same chunk count. For a client frame-rate claim, record the FPS window and the frame time, not a screenshot of the debug overlay.

## Limits

- `/perf` is an interval sampler, not a sampling profiler. It cannot attribute time to a method.
- `[gen-stage]` is temporary instrumentation; its format can change.
- `NACRECRAFT_PACKET_LOG=1` logs every packet and is far too expensive for a performance run.
- GC/JIT monitors add EventPipe/EventListener overhead. Their log lines can be disabled with `NACRECRAFT_GC_LOG=0` and `NACRECRAFT_JIT_LOG=0`.
- The NCLR JIT prologue check adds a call per frame on x64 (Windows and Linux); see [Catchable stack overflow](../NCLR/runtime-stack-overflow.md).

See [Server runtime](../Internals/server-runtime.md) and [World generation](../Internals/worldgen.md) for the stages being measured.
