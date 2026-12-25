# Vanilla and NacreCraft

NacreCraft targets Minecraft 26.2 and keeps the file formats and wire protocol. This page lists where the implementation deliberately differs from the vanilla Java code. It is not a gameplay guide: block behaviour, mob AI, redstone rules and similar mechanics are covered by the Minecraft Wiki.

## Distribution and code shape

| Vanilla | NacreCraft |
| --- | --- |
| One `client.jar` and one `server.jar`, each a tree of packages under `net.minecraft.*`. | A graph of .NET assemblies. Entry, runtime metadata and the start launcher sit in the output root; managed dependencies and the boot/loader chain sit in `libs/`; kernel assemblies load from `kernel/` on demand. |
| The jar contains code, assets and data. | The jar is only a source of assets and data. The code is compiled C# and the jar is never loaded as code. |
| Obfuscated names in release jars, remapped for development. | No obfuscation or remap step. Names stay close to the official-style names. |
| The server jar is the dedicated server. | `NacreCraft.Server` is the dedicated shell; `NacreCraft.Game` holds the gameplay both sides share. |

The kernel split is not packaging sugar. `kernel/*.dll` assemblies are resolved through `EmbeddedAssemblyLoader`, and a mod's IL rewrite runs at that resolution. Stage0 adds a pre-entry pass for the loader chain, entry point and main aggregate, which are already loaded when normal resolution begins. See [Architecture](./architecture.md) and [Mod loading flow](../Modding/mod-loading.md).

## Host and runtime

- NacreCraft runs on .NET 10. The client and server are separate executables, not JVM processes.
- Windows x64 Release publishes carry NCLR (NacreCraft.Runtime), a CoreCLR fork that turns a stack overflow into a catchable `StackOverflowException` and provides startup static optimization. Other platforms run on the stock .NET runtime unless a matching NCLR build is supplied. See [NCLR](../NCLR/runtime.md).
- The native layer is a Rust `cdylib` loaded as a CoreCLR profiler. It writes reports for hardware faults, serves ReJIT requests and provides the native error window. It is not a JVM agent and does not use JVMTI.
- A process that starts without the profiler restarts itself once to attach the native layer. Mod `preLaunch` and `main` run again in the restarted process. See [Lifecycle](./lifecycle.md).

## Bootstrap

| Vanilla | NacreCraft |
| --- | --- |
| `Main` initializes the game and then runs the server or client. | The entry point opens early debug logging, runs `Stage0Bootstrap` for loader/start/main load-time rules when needed, registers the kernel assembly loader, runs the mod bootstrap in a private context, then calls `ServerMain.Run` or `ClientMain.Run`. |
| `Bootstrap.bootStrap` validates and freezes the built-in registries. | The kernel's `Bootstrap.BootStrap` does the same, but the game layer fills its registries in two passes around the data-driven load: `BootstrapBeforeDataLoad` and `BootstrapAfterDataLoad`. |
| Registry elements are decoded from the data pack during startup. | `RegistryDataLoader.Load` decodes the same element kinds, pre-creates every element's holder so forward references resolve, parses and decodes files in parallel, and registers on one thread. The server continues with built-in fallbacks when no jar or data pack is present. |
| The dedicated server has no GUI. | The server opens an Avalonia window by default on a desktop and runs the tick loop on a background thread. `--nogui` or bare `nogui` selects the headless path. |
| The client renders through OpenGL. | The client renders through Vulkan (`Blaze3d`). |

## Modding

| Vanilla with Fabric | NacreCraft |
| --- | --- |
| Mixins rewrite classes at load time; the loader is a Java agent. | `NacreCraft.ModLoader` scans mods statically. Stage0 first rewrites the loader chain, entry point, main aggregate and targeted assemblies in a collectible context before running the rewritten entry; the normal pass then rewrites kernel targets before first load and submits `RuntimeInject` rules through ReJIT. Ordinary mod rules can target the loader/start/main chain except `Boot` and `Logging`. |
| `fabric.mod.json` with entrypoints and mixin configs. | `ncmod.json` schema v2 embedded in the mod dll, with `preLaunch`, `main`, `client` and `server` entrypoints, dependency tables, hook rules and mixin rules. |
| Mixin annotations are the primary authoring surface. | Hook rules can be written in the manifest or as annotations; annotation rules win when both declare the same injection point. |
| Dependencies are separate jars on the classpath. | Dependencies can be embedded as `.dll` resources in the mod and are resolved jar-in-jar style. |

The hook vocabulary, patch modes and failure reporting are documented in [Injection and lifecycle](../Modding/modapi-injection.md).

## Configuration and state

NacreCraft keeps the vanilla file names where the meaning is the same, and adds a few explicit layers:

- `Server.Args` and `Client.Args` provide a per-installation baseline. Command-line keys override matching keys from the file, and the file is never rewritten.
- `server.properties` is generated with defaults, old files gain missing keys, and matching command-line options apply for one run without changing the file.
- `options.txt` keeps the vanilla key names for the settings NC implements; unsupported vanilla options are ignored.
- `nc-language` and `nc-debug-commands` are NacreCraft-specific `server.properties` keys.
- `--output-dir` moves the entire program root, including logs, crash reports, worlds, assets and configuration. Vanilla resolves most of these against the working directory or the game directory.

See [Configuration](../Operating%20NacreCraft/configuration.md) for the full precedence model.

## Diagnostics

| Vanilla | NacreCraft |
| --- | --- |
| `logs/latest.log` and rotated gzipped logs. | Timestamped `logs/<time>.log` files; older sessions are packed into `.tar.zst` archives. |
| `crash-reports/crash-<time>-<role>.txt` for managed crashes; the JVM writes `hs_err_pid` for hard faults. | Managed crashes use the same `crash-<time>-<role>.txt` shape. Hardware faults are written by the native layer as `native-crash-<stamp>.txt`. Pre-kernel faults use `early-<kind>-<time>.txt`. |
| JFR or external profilers for runtime traces. | `--trace` records an EventPipe `.nettrace` under `traces/`, with no elevation required. |
| `--debug` is not a vanilla server switch. | `--debug` enables verbose console and file logs, the detailed format and the loader's injection diagnostics. |

See [Diagnostics](../Operating%20NacreCraft/diagnostics.md).

## Compatibility that is intentional

The following are not divergences and should keep working across the two implementations:

- NBT layout, region and chunk formats, registry ids and saved-data paths.
- The DFU world upgrade chain and `DataVersion` handling.
- Packet ids, payload layouts and the connection phases for protocol 776.
- `level.dat`, player data and the vanilla world directory structure.
- Resource and data pack formats, including `pack.mcmeta` and pack selection ids.

Worlds and data packs therefore keep their meaning when moved between a vanilla server and a NacreCraft server of the matching version. This is a format guarantee, not a claim that every gameplay feature is already implemented; the pages under [Start Here](../Start%20Here/introduction.md) describe what currently works.
