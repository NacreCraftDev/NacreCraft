# Startup static optimization

NCLR's second capability is startup static optimization: moving data that CoreCLR would normally discover only by running the program - hot call counts, PGO influence, inline hints, static block/type profiles, tier choices, precompilation targets, GC roles and thread-pool bounds - to startup configuration that is read before any managed code executes. The goal is faster startup and warmup, especially for short-lived managed processes such as the NacreCraft client that may be restarted frequently and still contain clear startup hot spots.

This page explains the idea, what can be configured, how NCLR implements it and what it changes. The runtime overview is in [NCLR](./runtime.md).

## Why startup-time hints

CoreCLR is an adaptive runtime. By default it assumes a process will live long enough for runtime observations to pay off:

- Tiered compilation starts methods in a quick Tier 0 form and promotes them after call-count thresholds and an initial call-counting delay; OSR counters decide when long-running loops are replaced.
- Dynamic PGO instruments an intermediate tier, collects block counts and type profiles, and re-JITs methods using that data. Inlining decisions and guarded devirtualization consume the profile afterward.
- GC modes and budgets and thread-pool worker limits adapt over time, and thread-pool hill climbing adjusts thread counts as work arrives.

That is the right default for a long-running server, but it delays optimization during startup. A NacreCraft client often runs for a short time and starts again; registry and data parsing, world and chunk setup, network handling, rendering setup and gameplay hot paths may complete much of their work before the runtime has collected enough calls, waited out the tiering delay or finished dynamic PGO. A server also pays a deterministic startup cost when its hot paths are only optimized after the first seconds of operation.

NCLR lets an application provide optional JSON files during CLR startup. The runtime turns those files into the same internal inputs that its normal heuristics would eventually produce - faster tier promotion, selected JIT hints, static fallback profiles, simpler runtime presets - but applies them from the beginning of the process. This is not a separate compiler or a replacement optimization engine; it feeds CoreCLR's existing tiering, PGO, JIT and runtime configuration paths earlier.

The design deliberately keeps the runtime adaptive. Static `blocks` and `devirt` hints are used only as fallback profile data: once dynamic PGO data or ReadyToRun-embedded PGO data exists for a method, that runtime profile takes precedence. A long-running process therefore converges to measured behavior instead of being locked to startup guesses.

## What NCLR can preconfigure

### Configuration files and lookup

All files are optional JSON objects with comments allowed. They are read once during CLR startup, before managed code, and are not hot-reloaded. The configuration directory is resolved in this order:

1. `NC_CONFIG_DIR`, if set to a non-empty path.
2. The host-provided `APP_CONTEXT_BASE_DIRECTORY` (`AppContext.BaseDirectory`).
3. The directory containing the current executable, for custom hosts that do not provide `APP_CONTEXT_BASE_DIRECTORY`.

Missing files are silent; a malformed file prints a warning to stderr and is ignored; invalid entries are skipped.

| File | Purpose |
| --- | --- |
| `nacre-tiering.json` | Per-type/per-method tiered-compilation promotion weights |
| `nacre-pgo.json` | Per-type/per-method PGO influence multipliers |
| `nacre-jit.json` | Static JIT hints: `tier1`, `inlineBoost`, `blocks`, `devirt` and `precompile` |
| `nacre-runtime.json` | GC role presets and thread-pool worker bounds |

Formatting uses one key syntax for type and method entries:

```text
TypePattern[:MethodPattern[(ParameterTypes)]][, AssemblyName]
```

Type names use canonical metadata names: namespace separated by `.`, nested types by `+` (`Namespace.Outer+Inner`), and generic type definitions keep the backtick arity suffix (``System.Collections.Generic.List`1``). A method key appends `:Method`; an optional parameter list such as `(System.Int32,System.String)` disambiguates overloads (canonical `System.*` primitive names, nested `+`, generic definitions or constructed types, arrays `[]`, byref `&`, pointer `*`; return types are not part of the signature). A trailing `, AssemblyName` restricts matching to one simple assembly name (case-insensitive, `.dll` optional). `*` and `?` wildcards are supported in type and method name patterns. When several entries match, the most specific one wins: method over type, explicit signature over none, assembly-qualified over unqualified, exact over wildcard; equal specificity uses the last definition in the file.

Example keys:

```json
{
  "NacreCraft.Network.PacketProcessor": 30.0,
  "NacreCraft.World.ChunkManager:Update*": 2.0,
  "NacreCraft.Network.PacketProcessor:Handle(System.Int32), NacreCraft.Network": 8.0
}
```

### Tiering weights (`nacre-tiering.json`)

Weights are positive numbers in the range `0.01`-`100.0`, default `1.0`, attached to type or method keys (including overload signatures, wildcards and assembly qualifiers).

- Call-count threshold for each method's code version is scaled to `ceil(baseThreshold / weight)`, clamped to `[1, 65535]` (after the existing cast-helper adjustment).
- Methods whose effective weight is greater than `1.0` are placed in a high-priority optimization queue ahead of normal methods.
- Methods whose effective weight is greater than `1.0` bypass the initial call-counting delay individually, so configured startup hotspots begin counting calls immediately. Unconfigured methods and methods with weight `<= 1.0` keep the normal process-wide delay, preserving cold-path behavior.
- OSR initial patchpoint counters are scaled by `1 / weight` (rounded up, minimum 1) for the root method, so loops in weighted types/methods trigger OSR sooner.

### PGO weights (`nacre-pgo.json`)

Weights are in the range `0.05`-`16.0`, default `1.0`, using the same type/method key syntax. When a root method has profile weights, the weight multiplies the JIT's profile-scale coefficient in the default `ExtendedDefaultPolicy` inliner:

- Trusted profile: `multiplier *= (1 - profTrust) + min(profileFrequency, 1) * (profScale * pgoWeight)`
- Untrusted profile: `multiplier *= min(profileFrequency, 1) * (profScale * pgoWeight)`

A weight above `1.0` makes PGO-hot call sites in the configured type/method more attractive to inline; a weight below `1.0` dampens profile influence. The weight applies only when profile data exists and is applied to profile-driven inlining in `ExtendedDefaultPolicy`.

### Static JIT hints (`nacre-jit.json`)

`nacre-jit.json` contains `types` (type keys only) and `methods` (method keys). Method fields override matching type fields; unset fields fall back to the matching type entry. The containment is enabled by default and can be disabled with `NC_STATIC_OPT=0` (or `false`/`off`).

- **`tier1`** - When `true`, the method does not participate in tiered compilation: its first JIT compilation is optimized, no Tier0 code is generated and no call-counting stub is installed. This is equivalent to `[MethodImpl(MethodImplOptions.AggressiveOptimization)]` for the configured method. Such methods skip the dynamic PGO instrumentation tier, so pair this hint with static profile hints when desired.
- **`inlineBoost`** - A number in `[0.25, 16.0]` that multiplies the ExtendedDefaultPolicy IL size limit (`maxCodeSize`, clamped to `[8, 4096]` bytes) and the inline profitability multiplier for the root method. Values above `1.0` let larger or more expensive callees be inlined; values below `1.0` make inlining more conservative.
- **`blocks`** - A mapping from basic-block IL offset strings to positive execution counts. The VM synthesizes `BasicBlockIntCount` PGO schema records which the JIT consumes through its normal profile path (`fgIncorporateBlockCounts`, profile repair, block layout, loop and inlining heuristics). The synthetic profile is marked as trusted text PGO data. It is fallback-only: it is ignored when dynamic PGO or ReadyToRun-embedded PGO data exists for the method.
- **`devirt`** - A mapping from an IL offset string to an assembly-qualified likely target type name. The VM resolves the type and synthesizes a `GetLikelyClass` PGO schema record; the JIT treats the call site as a guarded-devirtualization candidate and emits a type guard, a direct call and the normal slow-path fallback. A wrong guess costs a type check and remains correct. Like `blocks`, it is used only when no dynamic or ReadyToRun PGO data is available.
- **`precompile`** - Marks a method for background precompilation after loader injection completes. The loader calls `System.Runtime.CompilerServices.NcRuntime.NotifyLoaderReady()`; a background thread resolves matching methods and calls `RuntimeHelpers.PrepareMethod` without executing method bodies or static constructors. `NcRuntime.WaitForPrecompile(ms)` waits for completion.

Precompile keys use the same syntax and additionally support closed generic type/method arguments: `Type`1<System.Int32>:Method(System.Int32)` and `Type:Method<System.Int32>(System.Int32)`. An assembly-qualified key loads the named assembly by simple name if it is not yet loaded (metadata load only), wildcard type/method patterns scan loaded types, parameters signatures filter overloads, and open generic definitions without concrete arguments are skipped. Precompilation must be triggered only after the loader has finished installing injection hooks and code rewrites; triggering JIT earlier would compile a method at its original location before injection.

### Runtime role presets (`nacre-runtime.json`)

`nacre-runtime.json` has optional `gc` and `threadPool` objects and is enabled by default (`NC_RUNTIME_OPT=0`, `false` or `off` disables it).

- **`gc`** maps boolean and integer fields to CoreCLR GC configuration keys before GC initialization: `server`, `concurrent`, `retainVM`, `noAffinitize`, `cpuGroup`, `largePages`, `conservativeGC`, `forceCompact`, `numaAware`, `gen0Size`, `lohThreshold`, `heapCount`, `maxHeapCount`, `heapAffinitizeMask`, `dynamicAdaptationMode`, `conserveMemory`, `highMemoryPercent`, `gen0MaxBudget`, `gen1MaxBudget`, `heapHardLimit`, `heapHardLimitPercent`, `regionSize`, `segmentSize`, `latencyMode`, `latencyLevel` and `compactRatio`. `server` updates the VM's startup GC heap type before the GC heap is created; other keys override matching `GCConfig` values queried by the GC. Configured keys take precedence over matching stock runtimeconfig/environment GC knobs; values are validated by CoreCLR's GC configuration parser. A single-CPU process still selects workstation GC.
- **`threadPool`** sets `minThreads` and `maxThreads` in `[1, 32767]` (`0` disables that JSON override). Values override matching `System.Threading.ThreadPool.MinThreads` / `MaxThreads` configuration for the managed portable thread pool, and `ThreadPool.GetMinThreads` / `GetMaxThreads` reflect them. If both are set and `maxThreads < minThreads`, `maxThreads` is ignored with a warning. These presets apply to `PortableThreadPool`, not `WindowsThreadPool` when `System.Threading.ThreadPool.UseWindowsThreadPool` is enabled.

### Environment switches

| Variable | Effect |
| --- | --- |
| `NC_CONFIG_DIR` | Explicit configuration directory, checked before `APP_CONTEXT_BASE_DIRECTORY` and the executable directory. |
| `NC_STATIC_OPT` | Enables or disables all `nacre-jit.json` static JIT hints and precompilation. Enabled by default; `0`, `false` or `off` disables. |
| `NC_RUNTIME_OPT` | Enables or disables `nacre-runtime.json` GC and thread-pool presets. Enabled by default; `0`, `false` or `off` disables. |
| `NC_PROFILE_TRACE` | Set to `1` to print `NCPROF:` diagnostics to stderr for configuration loading, matching, JIT decisions and precompilation. |
| `NC_STACK_RESERVE_KB` | Stack reserve for catchable stack overflow; see [Catchable stack overflow](./runtime-stack-overflow.md). |

## How it is implemented

### Startup parser and metadata matching

The central parser is `src/coreclr/vm/ncprofileconfig.h` / `ncprofileconfig.cpp`. `NCProfileConfig::Initialize()` runs from `EEStartupHelper()` in `src/coreclr/vm/ceemain.cpp` after `g_pConfig->sync()` and before any managed code. It reads the resolved configuration directory with RapidJSON (comments allowed, UTF-8 BOM handling, size limits and warning paths), parses keys into type/method/signature/assembly patterns, builds sorted read-only tables, and exposes lookup functions for weights, JIT hints, precompile keys and runtime presets.

Runtime matching walks metadata without allocating managed memory: canonical type names are built from `IMDInternalImport` type definitions and nested-class chains; method parameter signatures are formatted from metadata signatures (primitives, nested types, constructed generics, arrays, byref/pointer and generic parameters); assembly qualifiers compare the module assembly's simple name. These lookups are safe under `GC_NOTRIGGER` scopes and code-version locks. `NCProfileConfig::ApplyRuntimePresets()` is called immediately after initialization to update the startup GC heap type when `gc.server` is configured.

### Tiering, OSR and delay bypass

- `CallCountingManager::SetCodeEntryPoint` in `src/coreclr/vm/callcounting.cpp` applies the weight threshold scaling for each code version.
- `TieredCompilationManager::AsyncPromoteToTier1` in `src/coreclr/vm/tieredcompilation.cpp` places methods with effective weight `> 1.0` in the high-priority optimization list drained before normal promotions.
- `CodeVersionManager` in `src/coreclr/vm/codeversion.cpp` asks `NCProfileConfig::ShouldBypassTieringDelay(method)` and skips the initial call-counting delay only for that method when its effective weight is above `1.0`; cold and unconfigured methods keep the normal delay path.
- `MethodDesc::DetermineAndSetIsEligibleForTieredCompilation` in `src/coreclr/vm/method.cpp` excludes `tier1` methods from tiered compilation so their first compile is optimized.
- The JIT scales OSR initial counters in `src/coreclr/jit/patchpoint.cpp` using the tier weight it receives from the VM.

### VM-to-JIT bridge without changing the JIT-EE interface

`src/coreclr/vm/jithost.cpp` implements the VM side of `ICorJitHost` and answers NCLR configuration queries using existing config keys: `NcPgoWeightsEnabled`, `NcTierWeightsEnabled`, `NcJitHintsEnabled`, `NcPgoWeight:...`, `NcTierWeight:...` and `NcInlineBoost:...`. `invokeCompileMethod` in `src/coreclr/vm/jitinterface.cpp` records the root `MethodDesc` being compiled in a thread-local (`NCProfileConfig::SetCurrentJitMethod`) so a query from the JIT can resolve the full type/method/overload/assembly rule against the current root method without adding a new JIT-EE callback or changing the interface ABI.

The JIT side consumes those values in `src/coreclr/jit/compiler.cpp` / `compiler.h`, `jitconfigvalues.h`, `inlinepolicy.cpp`, `patchpoint.cpp`, `fgprofile.cpp` and `importercalls.cpp`: `compCompile` caches the tier weight, PGO weight and inline boost per compilation; `ExtendedDefaultPolicy` applies the boost and PGO scale; the inliner and guarded-devirtualization code consume the static profile through normal paths.

### Static PGO fallback

`src/coreclr/vm/pgo.cpp` implements `GetNcStaticPgoHints`: it builds an in-memory `PgoInstrumentationSchema`/data buffer for `BasicBlockIntCount` records from `blocks` and `GetLikelyClass` records from `devirt` (resolving the assembly-qualified target type into a `TypeHandle`). `PgoManager::getPgoInstrumentationResults` checks text-format, dynamic and ReadyToRun PGO sources first and calls the NCLR static-hint function only when none is available, marking the synthetic profile as trusted text PGO. This ordering is intentional: static data helps the first compilation before runtime observations exist, and measured PGO from a long-running workload replaces it later.

### Precompilation API

`NcRuntimeConfig_*` QCalls in `ncruntimeconfig_qcall.h` / `qcallentrypoints.cpp` expose the configured precompile key list and trace hook to CoreLib. `src/coreclr/System.Private.CoreLib/src/System/Runtime/CompilerServices/NcRuntime.cs` implements `NotifyLoaderReady()` and `WaitForPrecompile(ms)`: the former starts a background thread, the latter waits for it. The worker parses each key with the same syntax, resolves types and assemblies (loading an assembly-qualified assembly on demand), matches overload parameter signatures and closed generic arguments, and calls `RuntimeHelpers.PrepareMethod` on each closed matching method. The public reference declarations live in `src/libraries/System.Runtime/ref/System.Runtime.cs` so trimming and ApiCompat retain the API. Calling `NotifyLoaderReady()` only after loader injection is complete keeps the injection window intact; precompilation compiles but does not execute method bodies or static constructors.

### GC and thread-pool presets

`ceemain.cpp` applies `gc.server` through `NCProfileConfig::ApplyRuntimePresets()` before GC heap initialization. `src/coreclr/vm/gcenv.ee.cpp` consults `NCProfileConfig` GC boolean/integer overrides in `GCToEEInterface::GetBooleanConfigValue` / `GetIntConfigValue`, so overridden keys override stock configuration when `GCConfig::Initialize` queries them. For thread-pool bounds, QCalls `NcRuntimeConfig_GetThreadPoolMinThreads` / `GetThreadPoolMaxThreads` let `NcRuntime` read the JSON values; `src/libraries/System.Private.CoreLib/src/System/Threading/PortableThreadPool.cs` uses them as forced min/max worker bounds, falling back to existing `System.Threading.ThreadPool.*` configuration when unset.

## What it gives NacreCraft

- **Faster startup and warmup.** Configured hot methods can skip Tier 0 or reach optimized Tier 1 earlier, skip the initial call-counting delay individually, trigger OSR sooner and use profile/type hints that improve inlining, block layout and guarded devirtualization from the first execution. Startup-heavy paths do not have to wait for the runtime to observe calls over time.
- **Better short-lived client behavior.** A NacreCraft client may be restarted often and may not live long enough for default tiered compilation and dynamic PGO to optimize its startup and gameplay hot spots. Startup hints let such a process behave more like a warmed-up runtime during its short lifetime, while background precompilation moves JIT work off the first sensitive calls after loader injection.
- **Deterministic server startup.** Server startup (registry loading, chunk/level setup, network and command paths) can be configured for the same early optimization; GC and thread-pool presets also reduce per-process adaptation variance.
- **Safe fallback and no regression by default.** Missing files or disabled switches (`NC_STATIC_OPT=0`, `NC_RUNTIME_OPT=0`) leave stock CoreCLR heuristics untouched. Static `blocks`/`devirt` are fallback-only and are replaced by dynamic or ReadyToRun PGO once it exists; the runtime remains free to adapt to the actual workload.

## Diagnostics

Set `NC_PROFILE_TRACE=1` to emit `NCPROF:` lines to stderr, including:

- `loaded tiering=N entries pgo=N entries jitTypes=N jitMethods=N precompile=N tieringFast=N staticOpt=0|1 gcBool=N gcInt=N tpMin=N tpMax=N runtimeOpt=0|1`
- `using config directory from NC_CONFIG_DIR` and `APP_CONTEXT_BASE_DIRECTORY unavailable; using executable directory for profile config`
- `tier threshold type=... weightMilli=... base=... effective=...`
- `tiering delay bypass method=... weightMilli=...`
- `tier1-first method=...`
- `jit weight lookup key=... milli=...`
- `jit inline candidate calleeIL=... maxIL=... boostMilli=... decision=...`
- `jit inline profitability calleeIL=... multiplier=... threshold=... calleeSize=... accepted=...`
- `static pgo hints method=... blocks=... devirt=...`, `jit block weight ilOffset=... weight=...`, `jit gdv ilOffset=... classes=... methods=...`
- `gc bool override key=... value=0|1`, `gc int override key=... value=...`, `runtime preset gc.server=0|1`
- `managed precompile complete prepared=N/M`

## Limits

- Static hints are guesses. Incorrect `blocks` or `devirt` data can hurt block layout or inlining decisions before runtime profile data exists; guarded devirtualization remains correct through its type guard and slow path.
- `blocks` and `devirt` are ignored whenever dynamic or ReadyToRun PGO profile data exists for the method. This is intentional so long-running processes use measured behavior.
- `tier1` skips dynamic PGO collection for the method; such methods do not receive dynamic PGO benefits unless static profile hints are supplied.
- `inlineBoost` values that are too large can increase code size, I-cache pressure, JIT time and register pressure; the configured range is `0.25`-`16.0`.
- Method signatures cover parameter types only, not return types; return-type-only IL overloads share a rule. Wildcards apply only to type/method names. Weight and JIT hints match type/method definitions, including generic definitions, not constructed generic instantiations; constructed generic syntax is for precompilation.
- Configuration files are read once at startup and are not hot-reloaded. GC presets are limited to the documented boolean/integer field mapping and are validated by CoreCLR's GC configuration parser. ThreadPool presets apply only to `PortableThreadPool` when `UseWindowsThreadPool` is not enabled.
- Precompilation prepares only closed methods: open generic definitions are skipped unless concrete generic arguments are supplied. Assembly-qualified keys load the named assembly in the default load context if needed; wildcard scanning can inspect many types. It does not execute method bodies or static constructors and must be triggered after loader injection is complete.

For the complete configuration reference and implementation notes maintained with the runtime sources, see [NacreCraft.Runtime](https://github.com/NacreCraftDev/NacreCraft.Runtime).
