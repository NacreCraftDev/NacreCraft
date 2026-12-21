# Commands

NacreCraft uses a Brigadier-style command tree: literals, argument nodes, suggestions, a dispatcher and a command source. The tree is built once at server startup, then synced to clients so tab completion and syntax highlighting match the server.

## Execution model

`CommandManager` owns the dispatcher. Its constructor registers the built-in commands. ModApi publishes `ServerEvents.CommandRegister` from a probe placed on `EffectCommand.Register`, so mod commands join the same tree before it is synced to clients.

Commands can come from:

- a player chat command (`/…`), handled on the server main thread;
- the terminal console;
- RCON;
- a command block or a function;
- `/execute`, which layers entity, position, rotation, anchor and dimension overrides onto the source.

`ServerCommandSource` carries the sender name, permission level, output channel, entity, level, position and the `silent` flag. The `With*` methods used by `/execute` keep the feedback channel while replacing the execution context.

A parse or syntax failure is reported to the source as a command failure. A command that throws is reported and does not stop the server.

## Permissions

A player's permission level comes from the op list (0–4). The console has full permission. Each command declares its own requirement with `.Requires(source => source.HasPermission(n))`; `/help` only lists commands the source may use.

`op-permission-level` in `server.properties` sets the default level granted by `/op`. `function-permission-level` controls what functions may execute.

## Command categories

The built-in tree covers the vanilla command surface. Representative groups:

| Group | Commands |
| --- | --- |
| World blocks | `setblock`, `fill`, `clone`, `fillbiome`, `place` |
| World state | `time`, `weather`, `worldborder`, `tick`, `forceload`, `seed`, `locate`, `spreadplayers` |
| Entities and players | `summon`, `kill`, `damage`, `effect`, `enchant`, `experience`, `gamemode`, `teleport`, `rotate`, `ride`, `spectate`, `attribute` |
| Items and inventory | `give`, `item`, `clear`, `loot`, `recipe` |
| Chat and display | `say`, `tellraw`, `title`, `msg`, `teammsg`, `list`, `particle`, `playsound`, `stopsound` |
| Teams and scores | `team`, `scoreboard`, `tag`, `trigger`, `advancement`, `bossbar` |
| Server control | `stop`, `save-all`, `save-on`, `save-off`, `reload`, `version`, `perf`, `jfr`, `whitelist`, `op`, `deop`, `kick`, `ban`, `pardon`, `ban-ip`, `pardon-ip`, `setidletimeout`, `transfer`, `publish`, `unpublish` |
| Data and functions | `datapack`, `function`, `schedule`, `return`, `execute` |
| World generation and structures | `raid`, `waypoint`, `dialog`, `chase` |
| Debug | `debug` (gated by `nc-debug-commands`), `debugconfig`, `debugmobspawning`, `debugpath` |

This is a map, not a syntax reference. `/help <command>` prints the smart usage for the exact tree the server built, including mod commands.

## `/execute`

`/execute` is the composition command. It supports the vanilla-style subcommands:

- `as`, `at`, `positioned`, `rotated`, `facing`, `align`, `anchored`, `in`;
- `if` / `unless` with block, biome, loaded, dimension, score, blocks, entity, data, function and stopwatch conditions;
- `store` into score or data;
- `on` placeholders;
- `run`.

The implementation builds a new `ServerCommandSource` for each layer, so the inner command sees the overridden entity, position, rotation, anchor or level without losing the reply channel.

## Functions and scheduling

`function` runs a function from the data pack. The function library is attached to the server resource listeners, so `/reload` carries it along. `schedule` queues a function or command by game time. Macros use the function macro syntax; the execution engine resolves placeholders and decimal/hash handling in the command context.

## Reload

`/reload` reloads the resource manager and tags, then rebinds tag sets. It does **not** reload registry elements or code; a data pack that adds registry elements needs a restart. See [Registries and bootstrap](../Internals/registries.md#registry-access-and-tags).

## Saves and shutdown

- `/save-all` forces a save now.
- `/save-off` disables autosave and manual saves.
- `/save-on` re-enables them.
- `/stop` stops the server through the normal shutdown path, including the world flush.

The shutdown path is described in [Server runtime](../Internals/server-runtime.md#autosave-and-shutdown).

## Profiling commands

- `/perf start` and `/perf stop` require permission level 4. They report interval CPU time, managed allocation, GC counts and the tick-stage table. See [Performance](./performance.md#measurement-tools).
- `/jfr start|stop` exists for parity but reports that JFR is unavailable on .NET. Use `/perf` or `--trace`.
- `/debug trace on|off` starts and stops the EventPipe recorder when the debug tree is enabled.

## The debug tree

`/debug` is registered only when `nc-debug-commands=true` in `server.properties`. It exposes:

- `debug query block`, `debug remove block`, `debug place block`;
- `debug chunk list`, `debug chunk unload all`, `debug chunk load`;
- `debug commands list`;
- `debug summon`;
- `debug player ...` — chat, command, swing, move, look, walk, attack, interact;
- `debug tick query|rate|step|sprint|freeze|unfreeze`;
- `debug trace on|off`.

It can change blocks and spawn entities, which is why it is off in production.

## Mod commands

Mods subscribe to `ServerEvents.CommandRegister` and call `args.Register(name, description, builder)`. The builder is the same literal/argument builder the built-ins use. ModApi also records the registration in a ledger that `/ncmapi` can list.

A mod command runs on the same dispatcher, obeys the same source and permission model, and appears in `/help` and client suggestions.

## Limits

- The command tree is built at startup. A command registered later is not synced to clients.
- Permission levels are the vanilla 0–4 model; there are no per-command ACLs beyond `.Requires`.
- Command blocks and functions run through the same execution engine but have their own source and permission level.
- `/reload` is a resource/tag reload, not a hot code or registry reload.
- `/jfr` is a stub; use `/perf` or `--trace` for actual profiling.
