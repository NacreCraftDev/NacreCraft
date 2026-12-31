# Architecture

Vanilla Minecraft ships one jar per side: `client.jar` and `server.jar`, each a flat tree of packages under `net.minecraft.*`. NacreCraft does not patch or wrap those jars. It is a .NET 10 implementation compiled into a graph of assemblies, and the vanilla jar is used only as a source of assets and data files.

This page describes that assembly shape: what the build produces, how the pieces depend on each other, and how the kernel loads them at runtime. Gameplay parity and the vanilla reference are covered in [Vanilla and NacreCraft](./vanilla-divergences.md).

## From one jar to assemblies

The public tree contains 23 managed projects: 21 are listed in `NacreCraft.slnx`, and two more (`NacreCraft.Boot` and `NacreCraft.Logging`) are built because other projects reference them. Each project produces one assembly and belongs to a dependency tier (layer 0 depends on nothing; higher layers build only on lower ones):

- **Foundations** — layer 0 primitives, config, logging, the hook engine and the source generator; layers 1–2 add boot, codecs, utilities and the mod loader branch.
- **Kernel stack** — layers 3–8 provide NBT, registries, commands, DataFixer, network, storage and resources.
- **Kernel** — layer 9 `NacreCraft` is the aggregate kernel library. `NacreCraftKernel.Initialize` is its public entry, and `NacreCraft.dll` is the only kernel assembly the start projects reference directly.
- **Shared gameplay** — layer 10 `NacreCraft.Game` holds the world model, registries usage, commands, server-side gameplay and the game packet payloads.
- **Sides** — layer 11 `NacreCraft.Server` and `NacreCraft.Client` are process-level shells around `NacreCraft.Game`.
- **Entry points** — layer 12 `ServerStart`, `ClientStart` and `Loader` combine the kernel, side shell and mod bootstrap.

There is no remapping or obfuscation step. Type and namespace names stay close to the official-style names so the C# implementation can be compared with the Java reference side by side.

## Dependency graph

Arrows point from a project to the projects it references directly. The graph is acyclic; the build refuses a reference that would create a cycle.

```text
NacreCraft.ServerStart ──► NacreCraft, NacreCraft.ModLoader, NacreCraft.Server ──► NacreCraft.Game
NacreCraft.ClientStart ──► NacreCraft, NacreCraft.ModLoader, NacreCraft.Client ──► NacreCraft.Game
NacreCraft.Loader      ──► NacreCraft, NacreCraft.ModLoader, NacreCraft.Server, NacreCraft.Client
NacreCraft.Game        ──► NacreCraft, Network, DataFixer, Commands, Resources
NacreCraft.ModLoader   ──► NacreCraft.Boot, NacreCraft.Hook

NacreCraft ──► NacreCraft.Boot, Registry, Storage, Resources, Network, Commands
```

Below those layers:

```text
NacreCraft.Network    ──► Util, Nbt, Registry, DataFixer, Commands, Config
NacreCraft.Storage    ──► Primitives, Config, Util, Nbt, DataFixer, Registry
NacreCraft.Resources  ──► Util, Registry, Network
NacreCraft.Commands   ──► Util, Registry, Nbt
NacreCraft.DataFixer  ──► Codec, Util, Nbt, Commands
NacreCraft.Registry   ──► Primitives, Util, Nbt, Codec
NacreCraft.Nbt        ──► Primitives, Config, Codec, Util
NacreCraft.Util       ──► Boot, Primitives, Config, Codec
NacreCraft.Boot       ──► Logging
```

`NacreCraft.Codec` and `NacreCraft.DataFixer` use `NacreCraft.SourceGenerator` as an analyzer; the generator is not a runtime dependency. `NacreCraft.ModLoader` references only `NacreCraft.Boot` and `NacreCraft.Hook`, so the loader can run before any gameplay assembly exists. `NacreCraft.Hook` depends on Mono.Cecil and has no project references.

[Modules and responsibilities](./modules.md) lists what every assembly owns.

## Kernel directory and on-demand loading

The start projects do not ship every kernel assembly in the output root. `NacreCraft.KernelDeploy.targets` runs after build and after publish and sorts the managed output into three places:

| Location | Contents | Reason |
| --- | --- | --- |
| Output root | `NacreCraft.ServerStart.dll` / `NacreCraft.ClientStart.dll`, apphost, runtimeconfig and `deps.json` | Process entry and host metadata |
| `libs/` | `NacreCraft.Boot`, `NacreCraft.Logging`, `NacreCraft.Hook`, `NacreCraft.ModLoader`, the `NacreCraft` aggregate and third-party managed dependencies | Assemblies named by `deps.json` or needed by the loader chain |
| `kernel/` | `NacreCraft.Game`, `NacreCraft.Server`, `NacreCraft.Client`, `NacreCraft.Util`, `NacreCraft.Network`, `NacreCraft.Registry`, `NacreCraft.Storage`, `NacreCraft.Resources`, `NacreCraft.Commands`, `NacreCraft.DataFixer`, `NacreCraft.Nbt`, `NacreCraft.Codec`, `NacreCraft.Config`, `NacreCraft.Primitives` | Kernel sub-libraries removed from `deps.json` and resolved on demand |

`NacreCraft.Boot.EmbeddedAssemblyLoader` registers `AssemblyLoadContext.Default.Resolving` at the first line of the entry point. When normal resolution fails, it reads `kernel/<assembly>.dll`, `libs/<assembly>.dll`, then `<assembly>.dll` in the output root as a test-layout fallback, and loads the bytes with `LoadFromStream`. When a fallback rewriter is installed, it runs before the load.

`deps.json` resolves the `libs/` assemblies normally on the default loader path; an assembly there is therefore already loaded by the time a loader-level rule could run. Stage0 solves that by reading the `libs/` bytes itself and loading the rewritten images into a private context, as described below.

This indirection is the injection window for kernel sub-libraries. A sub-library is rewritten the moment it is first resolved, before the JIT compiles any method in it. Stage0 widens that window to the loader chain, entry assemblies and main aggregate. See [Mod loading flow](../Modding/mod-loading.md) and [Injection engine](../Modding/mod-injection.md).

## Stage0: rewriting the loader chain and entry point

`NacreCraft.ServerStart`, `NacreCraft.ClientStart` and `NacreCraft.Loader` all call `Stage0Bootstrap.TryRun` from their `Main` before `PrepareArgs`, `BootMods` or any kernel type is resolved. `Stage0Bootstrap` lives in the immutable `NacreCraft.Boot` layer and uses reflection for the old loader types, so `Boot` has no compile-time reference to `Hook` or `ModLoader`.

When mods contribute at least one `ILRewrite` rule, stage0 runs these steps:

1. Load the on-disk `NacreCraft.Hook` and `NacreCraft.ModLoader` into a collectible `AssemblyLoadContext`.
2. Scan and solve the same normal `mods/` directory, then build the rule table against every modifiable managed assembly: the kernel sub-libraries, `NacreCraft`, `Hook`, `ModLoader`, the current entry assembly and the mods themselves. `NacreCraft.Boot` and `NacreCraft.Logging` are the only NacreCraft assemblies excluded.
3. Rewrite every targeted assembly and the entry assembly with `HookEngine`, plus each solved mod assembly when another mod targets it. Rules that target `RuntimeInject` are left for the second pass.
4. Unload the old loader context and run the rewritten entry assembly inside a private `Stage0EntryLoadContext`. `Boot` and `Logging` stay in `AssemblyLoadContext.Default`; all rewritten NacreCraft and mod images are loaded into the private context, which reads unmodified kernel assemblies from the normal deploy locations as needed.
5. The rewritten entry `Main` calls `Stage0Bootstrap.TryRun` again, sees the reentry flag and continues normally. The rewritten `ModLoader` sees the pre-applied marker, skips `ILRewrite` rules and handles only `RuntimeInject`, mod preparation and mod phases.

Mods without load-time rules do not trigger stage0; the entry continues on the ordinary single-phase path. If stage0 cannot build a plan it logs a warning and the same fallback path runs. Boot and Logging are host infrastructure and are never injection targets.

## Entry points

The managed entry assemblies stay deliberately thin, with the stage0 bridge before the bootstrap call:

```text
NacreCraft.ServerStart.Program.Main
  → Log.SetLogDirectory / EarlyCrashGuard.Install
  → EmbeddedAssemblyLoader.Initialize
  → open debug sink from --debug (without loading Config)
  → Stage0Bootstrap.TryRun(ServerStart, server)
      → if a load-time rule exists: run rewritten entry in Stage0EntryLoadContext
  → merge Server.Args
  → ModBootstrap.Run(Server)
  → ServerMain.Run

NacreCraft.ClientStart.Program.Main
  → Log.SetLogDirectory / EarlyCrashGuard.Install
  → EmbeddedAssemblyLoader.Initialize
  → open debug sink from --debug (without loading Config)
  → Stage0Bootstrap.TryRun(ClientStart, client)
  → merge Client.Args
  → ModBootstrap.Run(Client)
  → ClientMain.Run
```

`PrepareArgs`, `BootMods` and `Launch` are marked `MethodImplOptions.NoInlining`. The JIT resolves every type named in a method body when it compiles that method, so putting the kernel calls in separate non-inlined layers keeps `ServerMain` and `ClientMain` (and their kernel references) unresolved until mod bootstrap has installed the rewriter. `Config` is not touched before stage0, which is why the early `--debug` sink setup uses only `Log` and not `DebugMode`.

`NacreCraft.Loader` is the combined development host. It takes `--server` or `--client` (default client), runs the same stage0 pass, then `ModBootstrap`, and dispatches to the matching main. The release archives use the dedicated `ServerStart` and `ClientStart` entries.

## Build and deployment shape

The start projects import three target files:

- `NacreCraft.KernelDeploy.targets` performs the kernel split and the deps.json strip described above. NoModloader builds also keep the composite `.r2r` image beside the entry executable.
- `NacreCraft.RuntimeOverlay.targets` turns a `Release` or `DebugPublish` publish on Windows into a self-contained `win-x64` publish and replaces the stock CLR with the NCLR (NacreCraft.Runtime) build. The overlay is on by default, downloads the pinned runtime package (`v10.0.13-nc.3` by default), and refuses `PublishSingleFile` because the CLR would be inside the bundle. `-p:NcRuntimeOverlay=false` publishes without it.
- `NacreCraft.ReadyToRun.targets` enables ReadyToRun for NoModloader builds: composite mode when the stock runtime is used, per-assembly ReadyToRun when the custom runtime overlay is active, and it aligns Crossgen2 with the pinned runtime and custom `System.Private.CoreLib`.

The native layer is built by the Rust crate in `NacreCraft.Native` and copied to `runtimes/<rid>/native/nacrecraft_native.dll` (or the platform equivalent). The runtime loads it as a profiler through `CORECLR_*` variables after the one-time restart described in [Lifecycle](./lifecycle.md).

The mod loader is part of the default build. `EnableModLoader=false`, or the `ReleaseNoMods` configuration, compiles `NC_NO_MODLOADER` into the start projects: the loader assemblies are not referenced, the bootstrap call is removed, and a `mods` directory is ignored rather than scanned.

## Compatibility surface

The assembly split changes how the code is built and loaded, not the formats it reads and writes. NacreCraft targets Minecraft 26.2 (protocol 776) and keeps the same NBT layout, registry ids, region and chunk formats, the DFU upgrade chain through 26.2 (data version 4903), and packet layouts. The Java reference is studied for behaviour; the implementation is C# rather than a line-by-line translation.
