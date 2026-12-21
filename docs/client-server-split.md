# Client and server split

NacreCraft is one codebase that produces two processes. The shared layer is large, but the two sides are separate assemblies with separate entry points, configuration and loops. Nothing is compiled twice with a side switch; a type lives on exactly one side of the graph.

## What both sides share

| Layer | Shared content |
| --- | --- |
| `NacreCraft` | Kernel initialization, launch arguments, language loading, registry bootstrap and freeze, settings models. |
| `NacreCraft.Game` | Blocks, items, entities, inventories, crafting, damage, effects, loot, advancements, biomes, structures, world generation, pathfinding, the level model and the game packet payloads. |
| `NacreCraft.Network` | Connection, varint framing, compression, packet registration, stream codecs and chat components. |
| `NacreCraft.Registry` | `Identifier`, registries, tags, environment attributes and registry codecs. |
| `NacreCraft.Storage` | Region files, chunk storage, palettes, lighting arrays, scheduled ticks and saved data. |
| `NacreCraft.Resources` | Pack discovery and `ResourceManager`. |
| `NacreCraft.Commands` | The command tree, dispatcher, arguments and sources. |
| `NacreCraft.Codec`, `Nbt`, `DataFixer` | Data formats and the DFU upgrade chain. |

Both startup paths run the same registry data load, the same game bootstrap and the same freeze. A registry element decoded from a data pack means the same thing on both sides, which is what keeps singleplayer terrain consistent with a dedicated server.

## Server-only

`NacreCraft.Server` owns the dedicated process shell:

- `DedicatedServer`: the tick loop, world lifecycle, player list, initial spawn search, initial chunk load and shutdown flush.
- `ServerMain`: the dedicated startup order and console/GUI selection.
- RCON, GS4 query, the terminal command console and the Avalonia server GUI.
- The watchdog, the startup wiring for the management JSON-RPC listener, GC and JIT monitors, and the dedicated diagnostics.
- `NacreCraft.Server/Network/Protocol`: handshake, status, login and configuration handlers.
- `NacreCraft.Server/Dedicated`: the dedicated settings type and the dedicated player list.

The server does not reference `NacreCraft.Client`, and it does not contain rendering, input or audio code.

## Client-only

`NacreCraft.Client` owns everything that needs a window or a player:

- `Blaze3d`: the Vulkan renderer, shaders, pipelines, framegraph, textures, fonts and audio.
- GUI and screens, input, model and item rendering, world rendering, fog and gizmos.
- `MinecraftClient`: the client main loop, local level, connection and quick-play handling.
- `ClientMain`: the client startup order.
- `NacreCraft.Client/Network/Protocol`: login, configuration and game clientbound handlers.
- Realms, telemetry, client language handling and the client asset pipeline.

The client does not reference `NacreCraft.Server`; a singleplayer session is not a second dedicated process.

## The `Game/Server` folder

`NacreCraft.Game/Server` is not the dedicated server assembly. It is the server-side gameplay that both a dedicated process and a hosted world need: player management, block updates, dialogs, functions, notifications, progress, waypoints and the server side of the game protocol. The process wiring — listener, console, RCON, watchdog, GUI — stays in `NacreCraft.Server`.

The same distinction applies to `Game/Network/Protocol/Game`. Those packets describe gameplay and belong to the shared layer. The side assemblies add the packets that only make sense during their own connection phase.

## Structural differences

| Concern | Server | Client |
| --- | --- | --- |
| Entry assembly | `NacreCraft.ServerStart` | `NacreCraft.ClientStart` |
| Main | `ServerMain.Run` | `ClientMain.Run` |
| Mod environment | `ModEnvironment.Server` | `ModEnvironment.Client` |
| Working files | `server.properties`, `ops.json`, `whitelist.json`, bans, `usercache.json`, `world/` | `options.txt`, `resourcepacks/`, `assets/` |
| Language source | `nc-language` in `server.properties` | the `lang` key in `options.txt` |
| Pack source | built-in server pack plus `datapacks/` | built-in client pack plus `resourcepacks/` folders |
| World setup | initial spawn search, level storage, `level.dat`, initial chunks | no level storage or world preset load at startup |
| Loop | `DedicatedServer.Run` on the main thread or a background thread | Vulkan window loop or a 60 FPS headless loop |
| Desktop UI | Avalonia server window, enabled unless `--nogui` | Vulkan game window, disabled by `--nogui` |
| Protocol phase code | handshake, status, login, configuration | login, configuration, game |
| Shutdown | flush world, saved data and `level.dat` | stop the loop, dispose the GPU app, stop the trace |

## Choosing a side

When adding a feature, the dependency direction decides where it goes:

1. If the dedicated server and the client must both run it, it belongs in `NacreCraft.Game` or lower.
2. If it only makes sense with a window, input, audio or rendering, it belongs in `NacreCraft.Client`.
3. If it only makes sense for a headless or dedicated process — listener ownership, console commands, RCON, the watchdog — it belongs in `NacreCraft.Server`.
4. If it is framing or a protocol primitive used by both, it belongs in `NacreCraft.Network`; if it is a gameplay packet, it belongs in `Game/Network/Protocol/Game`.
5. If it must run before the kernel is resolved, it belongs in `Boot`, `Logging` or the loader chain, and it may not reference gameplay types.

The build enforces the direction: `NacreCraft.Server` references only `NacreCraft.Game`, and `NacreCraft.Client` references only `NacreCraft.Game`. A reference in the other direction would be a cycle.
