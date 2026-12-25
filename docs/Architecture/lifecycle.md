# Lifecycle

This page follows one process from the first managed instruction to a running server or client, then through shutdown. It describes the nodes NacreCraft adds or reorders; the vanilla boot sequence and its gameplay meaning are left to the Minecraft Wiki.

Two properties shape the whole pipeline:

- **Kernel assemblies load on demand, and the loader chain is rewritten before the entry runs.** Kernel sub-libraries resolve through `EmbeddedAssemblyLoader`, so their first resolution is the rewrite window. Stage0 covers the assemblies that are already on disk or loaded before that window (`Hook`, `ModLoader`, the start entry, the `NacreCraft` aggregate and targeted mods); the full rule is in [Stage0](#stage0-the-pre-entry-pass). Gameplay assemblies still must not be resolved before the loader has preloaded their rewritten bytes, which is why the entry point is split into non-inlined layers.
- **The native layer needs a fresh process.** CoreCLR reads the profiler environment only while it starts, so a cold process restarts itself once to attach `nacrecraft_native`. The restarted process repeats stage0 and the rest of the pipeline from the top.

## Shared entry pipeline

`NacreCraft.ServerStart.Program.Main` and `NacreCraft.ClientStart.Program.Main` run the same steps; only the environment value and the final main differ. `NacreCraft.Loader` uses the same sequence with a `--server`/`--client` selector.

| Node | Code | What it does |
| --- | --- | --- |
| 1. Early crash guard | `EarlyCrashGuard.Install` | Subscribes `AppDomain.UnhandledException` and `TaskScheduler.UnobservedTaskException` using only the BCL. A fault before the kernel handler exists still writes `crash-reports/early-<kind>-<time>.txt`. |
| 2. Kernel loader | `EmbeddedAssemblyLoader.Initialize` | Registers the `AssemblyLoadContext.Default.Resolving` callback that reads `kernel/<name>.dll`, `libs/<name>.dll` and the root fallback. Idempotent; the kernel calls it again later. |
| 3. Early debug sink | `Log.SetConsoleLevel` / `SetFileLevel` / `SetVerbose` | For `--debug`, opens the debug log output before stage0 without touching `DebugMode` in `Config`, which itself may be rewritten by a mod. |
| 4. Stage0 | `Stage0Bootstrap.TryRun` | When mods contain load-time rules, rewrites the loader chain, entry assembly and targeted assemblies in a collectible context, unloads it, and invokes the rewritten entry point in a private context. Details below. |
| 5. Argument file | `LaunchArgsFile.Merge` | Merges `Server.Args` or `Client.Args` into the command line. A key present on the command line removes every occurrence of that key from the file, then the command line is appended. |
| 6. Mod bootstrap | `ModBootstrap.Run(ModEnvironment.Server \| Client)` | After stage0, scans the mods directory again with load-time rules already applied, assembles only `RuntimeInject` rules, and prepares/initializes mods. On the fallback path without stage0 it performs the full rule build and preload itself. Details below. |
| 7. Launch | `ServerMain.Run` / `ClientMain.Run` | If mod bootstrap collected problems and a GUI is available, extracts the language files and shows the mod load failure window. Then enters the side-specific startup. |

The mod bootstrap node is the reason steps 5–7 live in separate `NoInlining` methods. Compiling a method resolves the types named in its body; keeping the kernel calls out of the bootstrap method keeps the kernel unresolved until the rewriter is in place. The early debug sink only uses `Log`, and stage0 only uses `Boot` plus reflection into the old loader copies, so `Config` and the rest of the kernel stay unresolved until stage0 finishes.

### Stage0: the pre-entry pass

`Stage0Bootstrap.TryRun` runs once at the top of the entry point. When the solved mod set has no `ILRewrite` rules it returns false and the normal single-phase path continues unchanged. Otherwise:

1. A collectible `AssemblyLoadContext` loads the on-disk `NacreCraft.Hook` and `NacreCraft.ModLoader`. Because the collectible load cannot share loader types from Default, stage0 reaches them through reflection; old reflection objects never cross the helper boundary, so the old context can unload.
2. It scans `mods/`, validates manifests and solves dependencies with the same `ModScanner` / `ModDependencies` code as a normal launch. The type index is built from every modifiable managed assembly: kernel `kernel/` libraries, `libs/` assemblies such as `NacreCraft`, `Hook`, `ModLoader`, and the current entry assembly. `NacreCraft.Boot` and `NacreCraft.Logging` are excluded as the immutable host layer.
3. `ModHooks.Build` assembles the rules, then `HookEngine` rewrites every targeted assembly plus the entry assembly. Target mod assemblies are rewritten through the same engine when another mod targets them. `RuntimeInject` rules are recognized but not applied in this pass.
4. The old context is unloaded. A `Stage0EntryLoadContext` loads every rewritten NacreCraft/mod image and the rewritten entry assembly into one private context. `Boot` and `Logging` remain in Default so the stage0 state, log sink and early crash guard are shared. NacreCraft references that were not rewritten are loaded into the private context from `kernel/` or `libs/` on demand.
5. `Stage0Bootstrap` sets the `AppContext` marker recording that load-time rules are pre-applied and invokes the rewritten entry `Main`. The rewritten entry calls `TryRun` again, sees the reentry flag and continues with argument merging and `ModBootstrap.Run`.
6. The rewritten `ModLoader` reads the marker, builds only `RuntimeInject` rules and skips `ILRewrite` and mixin rules because those instructions are already in the loaded images. Mod assemblies were already loaded into the private context by stage0, so `ModAssemblies.Load` and `ModLibs` reuse that context instead of loading duplicate copies.

`Stage0Bootstrap` also survives the one-time native restart: a cold launch runs it in the parent and again in the restarted child, just as it repeats `ModBootstrap.Run` and the mod phases.

### Mod bootstrap nodes

| Node | Code | What it does |
| --- | --- | --- |
| Scan | `ModScanner.ScanAll` | Reads each dll with `MetadataReader`, looks for the embedded `ncmod.json`, validates the v2 fields, collects annotated hook and mixin rules and constructs the typed manifest without `JsonSerializer` type caching. No assembly is loaded. Duplicate mod ids drop every copy. In the stage0 path this runs once in the old collectible context and once in the rewritten loader. |
| Solve | `ModDependencies.Solve` | Filters by `environment`, resolves `depends` through `provides` aliases and the virtual `nc-loader` id, enforces `breaks`, reports `conflicts`, adds `AssemblyRef` edges, and produces a dependency order. A cycle skips only its members. |
| Embedded libraries | `ModLibs.Register` | Registers `.dll` resources embedded in mods as a fallback for assembly resolution in the loader's own `AssemblyLoadContext` (jar-in-jar). Must run before rules are assembled so replacement classes can resolve their dependencies. |
| Rule assembly | `ModHooks.Build` | Builds a type-to-assembly index from the modifiable assembly metadata and mod metadata, merges annotation rules (first) and manifest rules, validates hook type, patch mode and placement, and records which mod claimed each injection point. After stage0, the same call runs with `skipILRewrite: true`, so only `RuntimeInject` rules and outcomes remain for the second pass. Mods are processed in id order. |
| Rewriter install | `EmbeddedAssemblyLoader.SetRewriter`, `ModAssemblies.Rewriter` | On the fallback path without stage0, kernel assemblies are rewritten when the resolution callback first reads them and mod assemblies when `ModAssemblies.Load` reads them. On the stage0 path this is unnecessary: every load-time target was rewritten into the private context before the entry continued. |
| Preload | `PreloadReplacers`, `PreloadTargets` | On the fallback path, replacement assemblies load first and kernel targets named by an `ILRewrite` rule are read, rewritten and loaded immediately. On the stage0 path, all preloads and mod assemblies already live in the private context. |
| Runtime injection | `ApplyRuntimeInjects` | For `RuntimeInject` rules, submits rewritten method bodies through the native ReJIT path. Finds the target in the loader's context first (so a stage0 entry assembly wins over the old host copy in Default) and falls back to other loaded contexts. Skipped with a warning when the native layer is not attached or the target is not loaded yet. |
| Prepare | `ModManager.LoadAllModsAsync` | Loads every solved mod assembly and resolves each entrypoint type: type exists, implements the phase interface, has a public parameterless constructor. No mod code runs yet. On the stage0 path the mod assemblies are already preloaded, so the manager reuses them. |
| Phases | `ModManager.LoadAllModsAsync` | Runs `preLaunch` for every mod, then `main` for every mod, in dependency order. A failing mod is marked `Error`; the remaining mods continue. |
| Snapshot | `NativeModSnapshot.Publish` | Hands the mod list to the native layer so a hardware-fault report can name the loaded mods. |

`client` and `server` entrypoints are not run here. `NcLoader.InvokeEntrypoints` drives them from the side after the game is up.

## The one-time native restart

`NacreCraft.Boot.NativeRelaunch` is called from `CrashHandler.Install`, which the kernel module initializer runs when `NacreCraft.Util` first loads.

- If `CORECLR_PROFILER_PATH` is already set, NacreCraft does not restart. When the path names NacreCraft's own native library, that instance is reused. When it names another profiler, NacreCraft leaves it in place and the run continues without native crash reports or ReJIT.
- If `--no-restart` is passed, or `NC_NATIVE_ATTACHED=1` is already in the environment, the process continues without restarting.
- Otherwise the process starts a child of itself with `CORECLR_ENABLE_PROFILING=1`, `CORECLR_PROFILER` set to the native GUID, `CORECLR_PROFILER_PATH` pointing at `nacrecraft_native`, and `NC_NATIVE_ATTACHED=1`. It forwards Ctrl+C, waits for the child, and exits with the child's code.
- When the native library cannot be found, the run continues without it and only logs a warning.

A cold start therefore normally executes the entry pipeline twice: the parent reaches the restart before `ServerMain.Run`/`ClientMain.Run` begins, and the child runs the whole pipeline with the profiler attached. The trigger is the first load of `NacreCraft.Util`, which is normally the JIT compiling `ServerMain.Run`/`ClientMain.Run` right after mod bootstrap, or earlier if a stage0 target or mod entrypoint touches it. In either case the parent stops before gameplay starts, and the child repeats stage0, mod bootstrap and the mod phases. Do not assume `preLaunch` or `main` ran only once in a cold launch: mod initialization must tolerate the restart.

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
