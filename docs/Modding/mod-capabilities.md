# Capabilities and limits

NacreCraft mods run in the same process, under the same runtime, with the same trust as the kernel. There is no sandbox and no permission model. This page lists what a mod can reach, when it can reach it, and where the hard edges are.

## Capability matrix

| Area | Surface | When |
| --- | --- | --- |
| Identity and dependencies | `ncmod.json`, `nc-loader`, `depends`/`provides`/`breaks`/`conflicts` | Before any mod code runs |
| Content | `NcContent.Register`: blocks and items, including custom `BlockBehaviour` and `Item` subclasses | During the content window, before registries freeze |
| Events | `ServerEvents`, `ClientEvents`, `NetworkEvents`, `NcEvent<T>` | After `main`, when the side publishes them |
| Commands | `ServerEvents.CommandRegister`, the Brigadier-style tree | Server startup, before the command dispatch begins |
| Networking | `NcNetworking.Register`, `NcChannel.SendToPlayer/SendToAll/SendToServer` | Both sides, once the connection exists |
| Packs | `NcModPacks.Register`, `RegisterFolder`, `RegisterZip` | Before the pack repository is built |
| World | `NcWorld`, `NcLevel`: blocks, levels, weather, border, time | Server side, after startup |
| Players | `NcPlayers`, `NcPlayer`: find, message, kick, teleport, health, game mode | Server side, after a player joins |
| Server state | `NcServer`, `NcServerSettings`, `NcGameRules`, `NcTickRate` | Server side, after startup |
| Lists | `NcLists`: whitelist, ops, bans, IP bans | Server side |
| Recipes | `NcRecipes`: lookup and crafting result | Server side, after recipes load |
| Registries | `NcRegistries`: typed registry views and lookups | Any time after bootstrap |
| Reflection | `NcAccess.Field/Property/Method/FindType` | Any time |
| Injection | Hook rules and annotations, `ILRewrite` or `RuntimeInject`, including Hook/ModLoader/start/main/kernel targets | Before target load (stage0 for loader chain/start/main) or through ReJIT |
| Mixins | Member moving into an existing type, including loader/start/main/kernel targets except Boot/Logging | Before target load (stage0 for loader chain/start/main) |

## Content registration

`NcContent.Register` is a one-shot window opened from the `content_register` Mark that ModApi places on `GameBootstrap.BootstrapAfterDataLoad`. It fires on both the server and the client, after vanilla blocks and items are present and before `Bootstrap.BootStrap` freezes the registries.

Inside the callback:

- `RegisterBlock(id, NcBlockSettings)` builds a settings block.
- `RegisterBlock(id, BlockBehaviour)` registers a custom block.
- `RegisterItem(id, Item)` registers a custom item.

Registration rejects a closed window, an id mismatch and a duplicate id. Block registration builds the default state and registers every state with the palette container factory, so a block added at this point participates in chunk palettes like a built-in one.

After the callback returns, the window closes. There is no second content window and no unregister.

## Events

ModApi publishes events from probes injected into the kernel. The event tables are static and can be subscribed from `main`; the probes fire later, when the corresponding code runs. Common groups:

- server phases and ticks (`Starting`, `Started`, `Stopping`, `Stopped`, `Tick`);
- commands (`CommandRegister`, `CommandExecuted`);
- players (`PlayerJoin`, `PlayerLeave`, `PlayerDisconnect`, `PlayerHurt`, `PlayerDeath`, `PlayerChat`);
- chunks and levels (`ChunkLoaded`, `ChunkUnloaded`, `ChunkSaved`, `LevelTick`, `SavedDataSaving`);
- blocks and items (`BlockChanged`, `BlockBroken`, `ItemDropped`, `PlayerBlockBreak`, `PlayerUseBlock`, `PlayerUseItem`, `PlayerInteractEntity`);
- network (`NetworkEvents.PacketReceived`, custom channel `Received`);
- client (`ClientEvents.Tick`, `Join`, `Disconnect`).

`NcEvent<T>.Subscribe` returns an `IDisposable`; dispose it to unsubscribe. Callbacks run on the thread that published the event, which is usually the server main thread, the client game thread or a network thread. Do not block that thread.

## Commands

`ServerEvents.CommandRegister` runs when the server command tree is built. A mod registers a literal or an argument builder with `.Register(name, description, builder)`. The command source exposes the sender, permission level and server. The dispatcher executes commands on the server main thread.

## Networking

`NcNetworking.Register(id)` creates a custom payload channel. The channel has:

- `Received` for incoming payloads (with the sending player and direction),
- `SendToPlayer`, `SendToAll` on the server,
- `SendToServer` on the client.

Payloads are byte arrays. A client that does not have the mod has no channel registered, so a server should only send a channel payload to clients that declared it or tolerate the disconnect.

## Packs

`NcModPacks` registers a resource or data pack from an assembly manifest, a folder or a zip, with a side (`Both`, `Client`, `Server`) and a priority. `ModPackCatalog` lists the contributed packs. This is the supported way to ship models, textures, language files, recipes, loot tables and other data-driven content without patching files into the installation.

## World and player access

The wrappers are thin, typed views over kernel objects:

- `NcWorld` reads and writes blocks, breaks blocks, reads levels, controls weather and the world border.
- `NcLevel` force-loads and unloads chunks, exposes height limits and rain/thunder state.
- `NcPlayers` finds players, sends chat and overlay messages, kicks, sets game mode and permission level, teleports, sets health and applies damage.
- `NcServer` exposes the server, overworld/nether/end, tick rate, game rules, settings, whitelist state, saving state, weather and command execution.
- `NcLists` exposes whitelist, op, ban and IP-ban operations.
- `NcRecipes` queries the recipe manager and computes crafting results.

Most of these require a live server. `NcServer.IsAvailable` is the guard; `Require()` throws when the server is absent.

## Reflection

`NcAccess` provides `FindType`, `Field`, `Property` and `Method`, returning handles with typed `Get`, `Set`, `Invoke` and `Invoke<T>`. This is a deliberate escape hatch for members the wrappers do not cover. It is also unstable by nature: a renamed kernel member breaks the call at runtime, not at build time.

## Injection and mixins

Ordinary `ncmod.json` hooks and mixins can target every managed NacreCraft assembly except the immutable host layer `NacreCraft.Boot` and `NacreCraft.Logging`. That includes `NacreCraft.Hook`, `NacreCraft.ModLoader`, `NacreCraft.ServerStart` / `ClientStart` / `Loader`, the `NacreCraft` main aggregate, `Config` and every kernel/gameplay assembly. No special mod format is required.

A hook rule can change:

- a whole method body,
- a call site,
- one call argument,
- a constructor call,
- a field read or write,
- a type check or box,
- a local variable read or write,
- a constant load,
- a function pointer,
- or add a probe/mark around a method.

A mixin rule can move fields, properties, events and methods into an existing type and add interfaces. The full vocabulary is in [Injection engine](./mod-injection.md). Loader-chain, start and main targets are rewritten by the stage0 pass before the entry executes; kernel targets are rewritten before their first load, and boot-layer assemblies remain off limits. See [Mod loading flow](./mod-loading.md#stage0-the-pre-entry-pass).

## Hard limits

| Limit | Detail |
| --- | --- |
| No unload | The mod set is fixed after bootstrap. There is no reload, unload or hot swap. (Stage0 unloads its temporary collector context, not mods.) |
| Boot layer is immutable | `NacreCraft.Boot` and `NacreCraft.Logging` are host infrastructure and cannot be injection targets. Hook, ModLoader, start/loader entries, the main aggregate and kernel assemblies are targetable. |
| Side separation | A server-only target does not exist on the client. Rules must declare their `environment`. |
| No new packet ids from the API | The API adds custom payload channels, not new vanilla packet types; a channel degrades gracefully when one side lacks the mod. A mod that changes the protocol itself (through injection) must be installed on both ends in the same version: the packet id space is shared with the vanilla 26.2 registry, a mismatched mod set desyncs dispatch on the side that is missing it, and a modified server no longer accepts an unmodded vanilla client. |
| Content types | The registration window adds blocks and items. Other registry types are not opened to mods. |
| One assembly load | A mod assembly cannot be loaded twice under the same name; stage0 preloads each solved mod once into the private loader context and the normal manager reuses it. |
| Frozen assembly set | An assembly loaded before the stage0/preload window cannot be rewritten. Boot and Logging are always already loaded; stage0 covers the loader chain, entry, main and targeted assemblies. |
| Runtime injection needs the profiler | `RuntimeInject` is skipped when the native layer is not attached. |
| No sandbox | A mod can call any managed API, open files, start threads and terminate the process. Only load mods you trust. |

## Timing constraints

| Moment | What is safe |
| --- | --- |
| `preLaunch` | Loader facades, metadata, static state; load-time rewrites are already applied by stage0/ModBootstrap, so touching a target type does not miss its rule. No world, no server. |
| `main` | The same, plus event subscription and content registration. The kernel has not started. |
| `client` / `server` | Live side objects through the wrappers. The world and players exist. |
| Event callback | Whatever the event documents; check `IsAvailable` for optional objects. |
| `Exit` | Recognized by the loader's shutdown helper, but not currently invoked by the server or client. |

A cold launch can run `preLaunch` and `main` twice because the process restarts to attach the native layer. Initialization that writes files, opens sockets or registers external state must be idempotent.

Forced debug note: a mod can rewrite `ServerStart`/`ClientStart`/`Loader` or `Config.DebugMode` through stage0 so debug is forced before `BootMods` and the rewritten `ModBootstrap.Run`. A `preLaunch`/`main` entrypoint runs after `BootMods` has chosen the early bootstrap log levels; setting `DebugMode.IsEnabled` there takes effect for `NacreCraftKernel.Initialize` and later work, not for loader lines already logged.

## Stability tiers

1. **ModApi facades** (`NcContent`, `NcNetworking`, `NcServer`, `NcWorld`, `NcPlayers`, events and the rest) are the intended surface. The PIT template catalog grades usage against them.
2. **Kernel types in hook rules** are necessary because a rule must name its target. They are version-sensitive; a kernel rename breaks the rule at load time with “in no known assembly” or “no anchor”.
3. **`NcAccess` reflection** is the most fragile. It works, but nothing checks it at build time.

The ModApi purity policy keeps the facade layer free of accidental kernel types, so a mod can usually be written against the facades plus a small number of hook targets.
