# Modules and responsibilities

The public repository contains the managed projects listed below: what each owns, and what it references directly. The Layer column matches the dependency tiers in the root [README](../../README.md#layout); higher layers build only on lower ones. `NacreCraft.Boot` and `NacreCraft.Logging` are not listed in `NacreCraft.slnx` but are built transitively because other projects reference them. See [Architecture](./architecture.md) for how the assemblies are deployed and loaded.

## Kernel and boot chain

| Layer | Assembly | Owns | References |
| --- | --- | --- | --- |
| 0 | `NacreCraft.Logging` | Log levels, the console and file sinks, the per-thread log buffers, history for the GUI, log rotation and `.tar.zst` archiving. Usable before anything else starts. | BCL and `ZstdSharp.Port` |
| 1 | `NacreCraft.Boot` | `AppPaths`, `EarlyCrashGuard`, `EmbeddedAssemblyLoader`, `NativeRelaunch` and `Stage0Bootstrap`. The layer that must work before any kernel sub-library resolves; stage0 uses reflection into the old Hook/ModLoader so Boot keeps no compile-time modding dependency. | Logging |
| 9 | `NacreCraft` | The kernel aggregate: `NacreCraftKernel.Initialize`, the module initializer, launch argument parsing, language loading, `SharedConstants` access, the built-in registry bootstrap and freeze, `ServerSettings`/`GameConfig` models, and the command-line argument file. | Boot, Registry, Storage, Resources, Network, Commands |

The start projects reference `NacreCraft`, the side assembly and (when the mod loader is enabled) `ModLoader`. They do not reference the lower platform libraries directly; those come in through the kernel and gameplay graph.

## Platform libraries

| Layer | Assembly | Owns | References |
| --- | --- | --- | --- |
| 0 | `NacreCraft.Primitives` | `BlockPos`, `ChunkPos`, `SectionPos`, `Vec2`/`Vec3`/`Vec3i`, `AABB`, `Direction`, `AxisCycle`, `GlobalPos`, hit results and physics primitives. | none |
| 0 | `NacreCraft.Config` | `SharedConstants` (version, protocol, world data version, chunk constants), `BuildInfo`, `DebugFlags`, `DebugMode`, `Fixes`. | none |
| 0 | `NacreCraft.SourceGenerator` | Compile-time generators for codec boilerplate and DataFixer schemas. It runs as an analyzer and is not shipped as a runtime dependency. | Roslyn packages |
| 1 | `NacreCraft.Codec` | The DFU-style `Codec`/`DataResult` framework, record codecs, map codecs, primitive codecs and the dispatch helpers used by registry element loading. | SourceGenerator (analyzer only) |
| 2 | `NacreCraft.Util` | Shared utilities: math, randomness, threading limits, crash handling, native crash registration, runtime trace recording, console interrupt handling, text helpers. | Boot, Primitives, Config, Codec |
| 3 | `NacreCraft.Nbt` | NBT tags, the binary reader and writer, SNBT-style text handling and visitors. | Primitives, Config, Codec, Util |
| 4 | `NacreCraft.Registry` | `Identifier`, `ResourceKey`, the writable and frozen registries, tags, environment attributes, registry codecs and id maps. | Primitives, Util, Nbt, Codec |
| 5 | `NacreCraft.Commands` | The command tree, dispatcher, argument types, suggestions and command source model. The game layer adds the concrete commands. | Util, Registry, Nbt |
| 6 | `NacreCraft.DataFixer` | The DFU implementation: schemas, types, optics, fixes and the 1.20.2 (3448) through 26.2 (4903) upgrade chain used for world data. | Codec, Util, Nbt, Commands, SourceGenerator (analyzer only) |
| 7 | `NacreCraft.Network` | Connection handling, varint framing, compression, packet registration and stream codecs, chat components and the protocol framework. Business packets live in the game layer. | Util, Nbt, Registry, DataFixer, Commands, Config |
| 7 | `NacreCraft.Storage` | Region files, chunk storage, palettes and bit storage, lighting arrays, scheduled ticks, saved data and the level storage access used by the server. | Primitives, Config, Util, Nbt, DataFixer, Registry |
| 8 | `NacreCraft.Resources` | Pack discovery, `ResourceManager`, pack metadata and the `LinkFs` view that makes a pack look like a file system. | Util, Registry, Network |

## Gameplay

| Layer | Assembly | Owns | References |
| --- | --- | --- | --- |
| 10 | `NacreCraft.Game` | Everything both sides share: blocks, items, entities, inventories, crafting, damage, effects, loot, advancements, world and level generation, biomes, structures, pathfinding, the server-side gameplay in `Game/Server`, the game packet payloads in `Game/Network/Protocol/Game`, `GameBootstrap`, `GameOptions`, `AssetsExtractor` and the client asset object preparation. | NacreCraft, Network, DataFixer, Commands, Resources |
| 11 | `NacreCraft.Server` | The dedicated process shell: `DedicatedServer`, the player list, the server tick loop, RCON, GS4 query, the terminal console, the Avalonia server GUI, the watchdog, the startup wiring for the management JSON-RPC listener (`JsonRpc` itself lives in `Game/Server`) and the GC/JIT monitors. | NacreCraft.Game |
| 11 | `NacreCraft.Client` | The client process shell: the Vulkan renderer (`Blaze3d`), GUI and screens, input, audio, client-side protocol handlers, Realms, telemetry, client language handling and the client asset pipeline. | NacreCraft.Game |

The split is by project, not by conditional compilation. There is no `#if CLIENT` / `#if SERVER` switch that compiles both sides into one assembly. The only build-time switch in this area is `NC_NO_MODLOADER`, which removes the loader from the start projects.

`NacreCraft.Game/Server` is gameplay logic used by the dedicated server (and by singleplayer world hosting). It is not the dedicated process shell; that is `NacreCraft.Server`.

## Modding and process entry

| Layer | Assembly | Owns | References |
| --- | --- | --- | --- |
| 0 | `NacreCraft.Hook` | The Mono.Cecil-based hook engine: hook rules, anchor matching, mixin member moving, IL rewriting and the client side of the native ReJIT injection. Used both by stage0 to rewrite Hook/ModLoader/start/main/kernel and by the normal loader path. | none (Mono.Cecil package) |
| 2 | `NacreCraft.ModLoader` | The mod contract: static scanning, `ncmod.json` v2 validation, dependency solving, annotation and manifest rule assembly, stage0-aware pre-applied second pass, load-time rewrites of kernel, loader, start, main and mod assemblies, phase invocation and the read-only mod API facades. | Boot, Hook |
| 12 | `NacreCraft.Loader` | A combined development host that takes `--server` or `--client`, runs stage0, mod bootstrap and dispatches to `ServerMain` or `ClientMain`. | NacreCraft, ModLoader, Client, Server |
| 12 | `NacreCraft.ServerStart` | The server process entry: early crash guard, kernel loader registration, early debug sink, stage0 rewrite pass, `Server.Args` merge, mod bootstrap, failure window, then `ServerMain.Run`. Also the project that imports the kernel deploy, runtime overlay and ReadyToRun targets. | NacreCraft, Server, ModLoader |
| 12 | `NacreCraft.ClientStart` | The client process entry, with the same chain for the client side and `ClientMain.Run`. | NacreCraft, Client, ModLoader |

## Separate artifacts

| Artifact | Owns |
| --- | --- |
| `NacreCraft.Native` | The Rust `cdylib` loaded as a CoreCLR profiler: hardware-fault crash reports, the managed mod snapshot, ReJIT request handling, IL and type helpers, logging, signals and the native error window. It is outside the solution and is copied into `runtimes/<rid>/native` by `NacreCraft.Native.targets`. |
| `NacreCraft.Runtime` | NCLR, the customized CoreCLR fork. It is a separate repository and is applied to Windows x64 `Release` and `DebugPublish` publishes by `NacreCraft.RuntimeOverlay.targets`. See [NCLR overview](../NCLR/runtime.md). |
| `NacreCraft.ModApi` | The mod-facing API package. It is a mod itself (`ncmod.json` plus facades) and is not part of the kernel build. |
| PIT / NCWA | The mod toolchain and account client, documented under [Tooling](../PIT/pit.md). |
| `NacreCraft.Deploy.*`, `NacreCraft.KernelDeploy.targets`, `NacreCraft.Native.targets`, `NacreCraft.RuntimeOverlay.targets`, `NacreCraft.ReadyToRun.targets`, `NacreCraft.StripKernelDeps.ps1` | Publish packaging: kernel assembly layout, native asset copy, custom runtime overlay, ReadyToRun preparation and deps.json cleanup. |

## Boundary rules

- `NacreCraft.Game` only contains code both sides genuinely share. Window, input, rendering and audio stay in `NacreCraft.Client`; the dedicated loop, console, RCON and GUI stay in `NacreCraft.Server`.
- `NacreCraft.Network` contains framing and the protocol framework. Packets that describe gameplay belong to `NacreCraft.Game/Network/Protocol/Game`; handshake, status, login and configuration handlers belong to the side that owns them.
- The kernel never hardcodes block, item or entity data. The game layer fills the registries through `GameBootstrap` before they freeze.
- A type named `Block` or `Entity` is referenced by its fully qualified name where a namespace segment would otherwise clash.
- The modding branch (`Hook`, `ModLoader`) may only reference the boot/logging layer (`Boot`, `Logging`, `Hook`). If `ModLoader` referenced a gameplay assembly, the ordinary fallback bootstrap would resolve it before the rewriter could be installed. Stage0 follows the same boundary by loading the old Hook/ModLoader through reflection from `Boot`.
- `NacreCraft.Boot` and `NacreCraft.Logging` are the immutable host layer. Every other managed NacreCraft assembly, including `Hook`, `ModLoader`, the entry assemblies, the `NacreCraft` aggregate and kernel gameplay assemblies, is a valid injection target through ordinary `ncmod.json` rules.
