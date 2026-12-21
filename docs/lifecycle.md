# Lifecycle

This page follows one process from the first managed instruction to a running server or client, then through shutdown. It describes the nodes NacreCraft adds or reorders; the vanilla boot sequence and its gameplay meaning are left to the Minecraft Wiki.

Two properties shape the whole pipeline:

- **Kernel assemblies load on demand.** The entry point must finish mod bootstrap before any gameplay assembly is resolved, or that assembly can no longer be rewritten. This is why the entry point is split into non-inlined layers and why the startup order is not simply "initialize everything, then run".
- **The native layer needs a fresh process.** CoreCLR reads the profiler environment only while it starts, so a cold process restarts itself once to attach `nacrecraft_native`. The restarted process repeats the pipeline from the top.

## Shared entry pipeline

`NacreCraft.ServerStart.Program.Main` and `NacreCraft.ClientStart.Program.Main` run the same five steps; only the environment value and the final main differ.

| Node | Code | What it does |
| --- | --- | --- |
| 1. Early crash guard | `EarlyCrashGuard.Install` | Subscribes `AppDomain.UnhandledException` and `TaskScheduler.UnobservedTaskException` using only the BCL. A fault before the kernel handler exists still writes `crash-reports/early-<kind>-<time>.txt`. |
| 2. Kernel loader | `EmbeddedAssemblyLoader.Initialize` | Registers the `AssemblyLoadContext.Default.Resolving` callback that reads `kernel/<name>.dll`. Idempotent; the kernel calls it again later. |
| 3. Argument file | `LaunchArgsFile.Merge` | Merges `Server.Args` or `Client.Args` into the command line. A key present on the command line removes every occurrence of that key from the file, then the command line is appended. |
| 4. Mod bootstrap | `ModBootstrap.Run(ModEnvironment.Server \| Client)` | Scans `mods/`, validates manifests, solves dependencies, assembles injection rules, installs the rewriter, preloads rewritten kernel assemblies, loads mod assemblies, and runs `preLaunch` then `main` for every mod. Details below. |
| 5. Launch | `ServerMain.Run` / `ClientMain.Run` | If mod bootstrap collected problems and a GUI is available, extracts the language files and shows the mod load failure window. Then enters the side-specific startup. |

The mod bootstrap node is the reason steps 3–5 live in separate `NoInlining` methods. Compiling a method resolves the types named in its body; keeping the kernel calls out of the bootstrap method keeps the kernel unresolved until the rewriter is in place.

### Mod bootstrap nodes

| Node | Code | What it does |
| --- | --- | --- |
| Scan | `ModScanner.ScanAll` | Reads each dll with `MetadataReader`, looks for the embedded `ncmod.json`, validates the v2 fields, collects annotated hook and mixin rules. No assembly is loaded. Duplicate mod ids drop every copy. |
| Solve | `ModDependencies.Solve` | Filters by `environment`, resolves `depends` through `provides` aliases and the virtual `nc-loader` id, enforces `breaks`, reports `conflicts`, adds `AssemblyRef` edges, and produces a dependency order. A cycle skips only its members. |
| Embedded libraries | `ModLibs.Register` | Registers `.dll` resources embedded in mods as a fallback for assembly resolution (jar-in-jar). Must run before rules are assembled so replacement classes can resolve their dependencies. |
| Rule assembly | `ModHooks.Build` | Builds a type-to-assembly index from kernel and mod metadata, merges annotation rules (first) and manifest rules, validates hook type, patch mode and placement, and records which mod claimed each injection point. Mods are processed in id order. |
| Rewriter install | `EmbeddedAssemblyLoader.SetRewriter`, `ModAssemblies.Rewriter` | Kernel assemblies are rewritten when the resolution callback first reads them; mod assemblies are rewritten when `ModAssemblies.Load` reads them. |
| Preload | `PreloadReplacers`, `PreloadTargets` | Replacement assemblies load first. Kernel assemblies named by an `ILRewrite` rule are read, rewritten and loaded immediately, before anything can resolve the original. |
| Runtime injection | `ApplyRuntimeInjects` | For `RuntimeInject` rules, submits rewritten method bodies through the native ReJIT path. Skipped with a warning when the native layer is not attached or the target is not loaded yet. |
| Prepare | `ModManager.LoadAllModsAsync` | Loads every solved mod assembly and resolves each entrypoint type: type exists, implements the phase interface, has a public parameterless constructor. No mod code runs yet. |
| Phases | `ModManager.LoadAllModsAsync` | Runs `preLaunch` for every mod, then `main` for every mod, in dependency order. A failing mod is marked `Error`; the remaining mods continue. |
| Snapshot | `NativeModSnapshot.Publish` | Hands the mod list to the native layer so a hardware-fault report can name the loaded mods. |

`client` and `server` entrypoints are not run here. `NcLoader.InvokeEntrypoints` drives them from the side after the game is up.

## The one-time native restart

`NacreCraft.Boot.NativeRelaunch` is called from `CrashHandler.Install`, which the kernel module initializer runs when `NacreCraft.Util` first loads.

- If `CORECLR_PROFILER_PATH` is already set, NacreCraft does not restart. When the path names NacreCraft's own native library, that instance is reused. When it names another profiler, NacreCraft leaves it in place and the run continues without native crash reports or ReJIT.
- If `--no-restart` is passed, or `NC_NATIVE_ATTACHED=1` is already in the environment, the process continues without restarting.
- Otherwise the process starts a child of itself with `CORECLR_ENABLE_PROFILING=1`, `CORECLR_PROFILER` set to the native GUID, `CORECLR_PROFILER_PATH` pointing at `nacrecraft_native`, and `NC_NATIVE_ATTACHED=1`. It forwards Ctrl+C, waits for the child, and exits with the child's code.
- When the native library cannot be found, the run continues without it and only logs a warning.

A cold start therefore normally executes the entry pipeline twice: the parent reaches the restart before `ServerMain.Run`/`ClientMain.Run` begins, and the child runs the whole pipeline with the profiler attached. The trigger is the first load of `NacreCraft.Util`, which is normally the JIT compiling `ServerMain.Run`/`ClientMain.Run` right after mod bootstrap. A mod whose entrypoint touches a `NacreCraft.Util` type can trigger it earlier, while phases are still running. In either case the parent stops before gameplay starts, and the child repeats the pipeline. Do not assume `preLaunch` or `main` ran only once in a cold launch: mod initialization must tolerate the restart.

The native library is looked up beside the executable first, then under `runtimes/<rid>/native`. `NC_NATIVE_PATH` overrides the search.

## Kernel initialization

`NacreCraftKernel.Initialize` is idempotent. It runs once per process, from `ServerMain.Run` or `ClientMain.Run`.

| Node | What it does |
| --- | --- |
| Early interrupt | `ConsoleInterrupt.InstallEarly` prints a marker and exits on Ctrl+C before the real handler exists. |
| Log levels | `--debug` switches both sinks to `Debug` and enables the verbose format (timestamp with milliseconds, file and line). |
| Loader | Calls `EmbeddedAssemblyLoader.Initialize` again; the call is a no-op after the entry point did it. |
| Hardware check | `HardwareCompatibility.EnsureSupported` refuses unsupported hardware before any native library is touched. |
| Language | Extracts the embedded language files into `lang/` and loads the default table, so loader and kernel logs have text. The configured language replaces it later. |
| Banner and version | Prints the startup banner and the exact build string used to match a crash report. |
| Arguments | `LaunchOptions.Parse` consumes kernel flags and options, and broadcasts everything else through `UnhandledArgument`. `GameOptions` has already subscribed. |
| Startup info | Under `--debug`, prints platform, version, protocol, world data version, target TPS and the kernel assembly list. |

After this call, `ServerMain`/`ClientMain` call `GameOptions.FlushPending`; a `--opt` that never received a value becomes a flag.

## Server startup

The order below is the order in `ServerMain.Run` and `DedicatedServer.InitServer`. Parenthesised names are the `[boot]`/`[init]` timing marks printed to the log.

| Node | What it does |
| --- | --- |
| Arguments and GUI decision | Declares `nogui`, `noconsole`, `potato` and `trace` as kernel flags. `--nogui` or bare `nogui` disables the Avalonia window; without a display server the GUI is disabled with a warning. Crash-window usage follows the decision. |
| Kernel | `NacreCraftKernel.Initialize` as above. (`args+kernel`) |
| Program root | `AppPaths.SetOverride` applies `--output-dir`; every later path (assets, logs, worlds, crash reports, traces) is resolved from it. |
| Trace | `--trace` starts an EventPipe capture under `traces/`. |
| Properties | Loads `server.properties`, generates defaults when missing, fills in keys added by newer builds, then lays matching command-line options over the file for this run. (`config+language`) |
| Language | Loads the table for `nc-language`. |
| Preset warmup | Builds the multi-noise preset search tree on a background task while the next steps run. |
| Assets | `AssetsExtractor` reads `--jar-path` and `--sounds-dir`: `assets/` and `data/` are extracted, `pack.mcmeta` is copied to the root. Without a jar this step logs and skips. (`assets`) |
| Packs | Builds the built-in server pack repository, selects every discovered pack, and attaches the `ResourceManager`. (`packs+language-table`) |
| Language table | Loads vanilla translations from the packs on top of the NC table. |
| Data components | `DataComponents.Bootstrap` registers component codecs and types that element JSON depends on. (`data-components`) |
| Game bootstrap, part 1 | `GameBootstrap.BootstrapBeforeDataLoad` fills blocks, fluids, items, entity types, attributes, particles, effects, carvers, features, structures and the other registries that decoded data refers to. (`game-bootstrap-before-data`) |
| Environment attributes | Registers the attribute table used by biome JSON. (`environment-attributes`) |
| Registry data | Waits for the preset warmup, then `RegistryDataLoader.Load` decodes noise, density functions, carvers, features, biomes, noise settings, dimension types, structures, trim material, jukebox songs and enchantments. Every element's holder is created before decoding, so forward references resolve; parsing and decoding run in parallel and registration stays on one thread. (`registry-data`) |
| Dimensions | `DimensionTypes.RegisterBuiltin` fills the fallback dimension types; `WorldPresets.Load` reads `worldgen/world_preset`. (`dimensions`) |
| Game bootstrap, part 2 | `GameBootstrap.BootstrapAfterDataLoad` fills what needs decoded data, `InjectStructureTemplates` attaches the template manager, and `Bootstrap.BootStrap` freezes the built-in registries. (`freeze`) |
| Server resources | `ReloadableServerResources.LoadResources` registers the tag reload listener and other data-driven reload listeners. (`server-resources`) |
| Level storage | Opens `LevelStorage` at the program root and creates the access for `level-name`. |
| Level data | Reads `level.dat`; a corrupt file refuses startup instead of being silently treated as a new world. The seed comes from `world_gen_settings.dat`, else `level-seed`. (`level-data`) |
| DataFixer and generator | Builds the 1.20.2 → 26.2 fixer (data version 4903), chooses the overworld generator from the loaded world preset, or falls back to the hard-coded noise generator. |
| Server object | Constructs `DedicatedServer`, which creates the dimension storages and persistent levels. (`server-ctor`) |
| Monitors | Starts the GC and JIT event monitors that feed the memory graph and debug lines. |
| Interrupt | Replaces the kernel Ctrl+C handler with `server.Stop()`. |
| Console and loop | Starts the terminal console, then either runs the server loop on a background thread with the Avalonia GUI on the main thread, or calls `InitServer` and `Run` on the main thread. |

`DedicatedServer.InitServer` then runs:

1. Search the initial spawn for a new world.
2. Start the network listener.
3. Start the watchdog and the management JSON-RPC listener.
4. Attach the function library to the resource listeners.
5. Start JMX statistics, GS4 query and RCON when enabled.
6. Write `level.dat` and schedule the first saved-data save.
7. Activate saved chunk tickets and load the initial chunks around spawn.
8. Print `Done (...)! NacreCraft server ready` and notify management subscribers.

Until the `Done` line the server is still starting; after it, `DedicatedServer.Run` ticks the worlds and accepts work.

## Client startup

The client runs the same kernel initialization but replaces the dedicated world setup with rendering and pack setup.

| Node | What it does |
| --- | --- |
| Kernel | `NacreCraftKernel.Initialize`, as above. |
| Program root | `--output-dir`, then `--trace` starts the client profiler. |
| Assets | Extracts jar assets and the audio directory. |
| Asset objects | `AssetObjects.Prepare` copies the launcher-downloaded objects named by `--assetsDir`/`--assetIndex`, including the missing language and font entries. |
| Data bootstrap | `DataComponents.Bootstrap`, `GameBootstrap.BootstrapBeforeDataLoad`, `EnvironmentAttributes.RegisterAll`. |
| Client options | `GameConfig.Load` reads `options.txt`; `--demo` and `--fullscreen` override the loaded values in memory. |
| Language | Loads the configured language. |
| Packs | Builds the built-in client pack plus every folder under `resourcepacks/`, and applies the saved pack selection. |
| Registry data | `RegistryDataLoader.Load` decodes the registries the client needs for rendering and singleplayer, with the same element order as the server. |
| Dimension fallback | `DimensionTypes.RegisterBuiltin`; the client does not load world presets or level definitions. |
| Freeze | `GameBootstrap.BootstrapAfterDataLoad`, then `Bootstrap.BootStrap`. |
| Client resources | `ReloadableServerResources.LoadResources` with `ClientLanguage` as an extra listener, so the pack languages are merged into the table. |
| Window | Unless `--nogui`, creates `VulkanGuiApp` with the configured VSync, size and fullscreen mode. `--nogui` skips the Vulkan pipeline and runs the headless loop. |
| Client object | Constructs `MinecraftClient` with the config, GPU app, resource manager and pack repository; sends the load-time telemetry. |
| Interrupt | Replaces the kernel Ctrl+C handler with `minecraft.Stop()`. |
| Quick play | `--quickPlayMultiplayer <host:port>` starts the connection on its own thread before the loop. |
| Loop | `MinecraftClient.Run` blocks: the window loop when a GPU app exists, otherwise a 60 FPS headless loop. |

The window loop sets the title screen and a startup overlay before the first frame. "Ready" on the client means that loop is running and the title screen is up; there is no equivalent of the server's `Done` line.

## Shutdown

**Server.** `Stop` first stops accepting connections, then the watchdog and the management listener. It notifies management subscribers, stops RCON and query, writes player data, disconnects players with `Server closed`, and flushes the kick packets. It then takes the world gate, waits for the background autosave, deactivates chunk tickets, saves every level's chunks, synchronizes, writes saved data and `level.dat`, and only then lets the base server stop. The log line `DedicatedServer shutdown flush finished` marks the completed flush.

**Client.** `minecraft.Stop()` ends the window or headless loop. The trace stops when `--trace` was used, the options subscription is removed, and the process logs `NacreCraft client stopped`; the client object, including the GPU app, is disposed at the end of the method.

Mod assemblies are never unloaded. The loader has a `ShutdownAsync` entry that calls a main-phase `Exit` method, but the current server and client shutdown paths do not invoke it; treat process exit as the only guaranteed end of a mod's lifetime.
