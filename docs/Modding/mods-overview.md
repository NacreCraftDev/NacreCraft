# Mods overview

A NacreCraft mod is a managed `.dll` placed in the `mods/` directory. The mod carries its declaration as an embedded resource named `ncmod.json`; the loader reads that resource with `MetadataReader`, so it can decide what a mod is and whether it may load without ever loading its assembly.

This page is the map. The exact contract is in [Manifest reference](./mod-manifest.md), the pipeline in [Mod loading flow](./mod-loading.md), and the rewriting mechanics in [Injection engine](./mod-injection.md).

## What is in a mod

| Part | Required | Purpose |
| --- | --- | --- |
| `ncmod.json` embedded resource | yes | Identity, version, environment, entrypoints, dependencies, hook and mixin rules. |
| Entrypoint types | no | Classes implementing the `preLaunch`, `main`, `client` or `server` phase interfaces. |
| Hook or mixin annotations | no | Rules declared next to the replacement method or source class. |
| Embedded dependency dlls | no | Libraries packaged as resources and resolved jar-in-jar style. |
| Icon resource | no | `icon.png` or the resource named by `icon` in the manifest. |

One dll is one mod. Two files declaring the same `id` are both dropped, because the loader cannot tell which copy the author meant.

## What a mod can do

- **Register content** — blocks and items through `NcContent.Register`, which opens after the vanilla registries are filled and before they freeze.
- **Subscribe to events** — server, level, player, block, command, packet and client events exposed by the ModApi wrappers.
- **Add commands** — through `ServerEvents.CommandRegister`, using the same command tree as the built-in commands.
- **Open network channels** — register a `NcChannel` and exchange custom payloads with clients that also have the mod.
- **Contribute packs** — add resource or data packs through `NcModPacks` and the pack catalog.
- **Read and change the world** — levels, blocks, players, game rules, weather, world border, tick rate and server settings through the wrappers.
- **Inject code** — rewrite a call site, method body, constructor, field access, type check, box, local variable, constant or call argument before the target assembly loads, or through ReJIT after it has loaded.
- **Mix members** — move fields, properties, events and methods from a mod class into an existing type, optionally adding interfaces.
- **Use reflection** — `NcAccess` exposes typed field, property and method handles when a wrapper does not cover a case.

The precise availability of each surface is listed in [Capabilities and limits](./mod-capabilities.md).

## What a mod cannot do

- It cannot rewrite `NacreCraft.dll`, `NacreCraft.Boot`, `NacreCraft.Logging`, `NacreCraft.Hook`, `NacreCraft.ModLoader` or `NacreCraft.Loader`. Those assemblies are kept out of the injectable kernel set.
- It cannot be unloaded or replaced while the process runs. The mod set freezes after bootstrap; there is no reload command.
- It cannot target a type from the other side and expect the rule to apply. A server-only type does not exist in the client process; the rule needs an `environment` and is filtered out on the wrong side.
- It cannot add a new vanilla packet id or registry type. It can add blocks, items and custom payload channels.
- It should not touch kernel types during `preLaunch` or `main`. Resolving a kernel assembly there can close the rewrite window before the loader has preloaded it; the kernel has not started yet, so only loader facades and other mods' metadata are guaranteed. See [Mod loading flow](./mod-loading.md#why-the-loader-runs-before-the-kernel).
- It cannot assume its initialization runs once per launch. A cold start restarts the process to attach the native layer; `preLaunch` and `main` run again in the restarted process. See [Lifecycle](../Architecture/lifecycle.md).

## Lifecycle at a glance

```text
mods/*.dll
  → static scan (metadata only)
  → manifest validation
  → dependency solve and environment filter
  → injection rules assembled
  → rewriter installed, target assemblies preloaded
  → every mod assembly loaded and entrypoints resolved
  → preLaunch for every mod
  → main for every mod
  → client / server phase when that side is up
  → process exit
```

A failure in one mod does not stop the others. A rejected manifest, a missing dependency, a load failure or an exception in a phase marks that mod as failed and the loader continues; the collected problems are shown in the failure window and written to the log.

## Where to start

- New to the mod contract: [Prerequisites and setup](./mod-development.md).
- Writing entrypoints: [Entrypoints and builds](./mod-development-code.md).
- Declaring dependencies and hooks: [ModApi, dependencies and injection](./mod-development-advanced.md).
- Shipping and troubleshooting: [Packaging and troubleshooting](./mod-development-shipping.md).
- The API surface: [ModAPI overview](./modapi.md).
