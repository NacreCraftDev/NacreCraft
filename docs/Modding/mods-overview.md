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
- **Inject code** — rewrite a call site, method body, constructor, field access, type check, box, local variable, constant or call argument before the target assembly loads, or through ReJIT after it has loaded. Targets can include `Hook`, `ModLoader`, the start entries, the `NacreCraft` aggregate and kernel assemblies.
- **Mix members** — move fields, properties, events and methods from a mod class into an existing type, optionally adding interfaces.
- **Use reflection** — `NcAccess` exposes typed field, property and method handles when a wrapper does not cover a case.

The precise availability of each surface is listed in [Capabilities and limits](./mod-capabilities.md).

## What a mod cannot do

- It cannot rewrite the immutable host layer `NacreCraft.Boot` or `NacreCraft.Logging`. Those two assemblies stay in the default context and implement stage0 itself; every other managed NacreCraft assembly (`Hook`, `ModLoader`, start/loader entries, the `NacreCraft` aggregate, `Config` and kernel/gameplay assemblies) is a normal injection target.
- It cannot be unloaded or replaced while the process runs. The mod set freezes after bootstrap; there is no reload command.
- It cannot target a type from the other side and expect the rule to apply. A server-only type does not exist in the client process; the rule needs an `environment` and is filtered out on the wrong side.
- It cannot add a new vanilla packet id or registry type. It can add blocks, items and custom payload channels.
- If it needs a debug flag forced before bootstrap, it must use a load-time hook on the start assembly, `Config` or the loader; a `preLaunch`/`main` entrypoint runs after the early bootstrap log levels are chosen. See [Mod loading flow](./mod-loading.md#debug-timing).
- It cannot assume its initialization runs once per launch. A cold start restarts the process to attach the native layer; stage0, `preLaunch` and `main` run again in the restarted process. See [Lifecycle](../Architecture/lifecycle.md).

## Lifecycle at a glance

```text
mods/*.dll
  → stage0 (if any ILRewrite/mixin rule): scan, validate, solve, rewrite loader chain + entry + targets, unload old ALC
  → rewritten entry runs in private context
  → static scan (metadata only)
  → manifest validation
  → dependency solve and environment filter
  → rule assembly (RuntimeInject only on the stage0 path)
  → preloaded images reused; runtime rules applied when present
  → every mod assembly resolved and entrypoints prepared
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
