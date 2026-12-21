# Server runtime

The dedicated server is `NacreCraft.ServerStart` calling `ServerMain.Run`, which constructs a `DedicatedServer` and runs the tick loop inherited from `MinecraftServer`. This page covers what happens after the server is ready; the startup order is in [Lifecycle](../Architecture/lifecycle.md).

## Process shape

```text
ServerStart.Program
  → mod bootstrap
  → ServerMain.Run
      → kernel, resources, registries, level storage
      → new DedicatedServer(...)
      → InitServer()
      → Run()  (MinecraftServer main loop)
```

`DedicatedServer` owns:

- one `PersistentServerLevel` per dimension, each with a `ServerChunkCache`, light engine, entity manager and ticket storage;
- the player list, connections, entity tracker, block-entity manager and saved-data storage;
- the network acceptor, RCON, GS4 query and management JSON-RPC listener;
- the watchdog, console and (optionally) the Avalonia window;
- the autosave task and the shutdown flush.

The base `MinecraftServer` owns the tick loop, tick-rate manager, command dispatcher, game rules and the world gate.

## Ready

`InitServer` searches the initial spawn, starts the network listener, the watchdog and the management listener, attaches the function library, starts query/RCON when enabled, writes `level.dat`, activates saved chunk tickets and loads the chunks around spawn.

`Done (...)! NacreCraft server ready` is printed only after the initial chunks reach `FULL`. Before that line the server is starting; after it, `Run` ticks the worlds.

## Main loop

`MinecraftServer.Run`:

1. Lets `TickRate.Tick()` settle the frame. A frozen server with no pending step does not advance world time.
2. Computes the target tick length from the tick rate. The default is 50 ms (20 TPS); sprint mode uses 0 and never sleeps.
3. Warns `Can't keep up! Is the server overloaded?` when the loop falls more than a second behind, then shifts the schedule forward.
4. Takes the world gate for the whole tick. A shutdown flush either waits for the tick or the tick does not run.
5. Drains console and queued commands on the main thread.
6. Calls `DedicatedServer.Tick`.
7. Records tick time and sleeps until the next target.

A tick exception is written as a crash report and stops the server through the normal shutdown path.

## Tick stages

`DedicatedServer.Tick` runs the following in order:

| Stage | Work |
| --- | --- |
| Activity and debug | Activity monitor, debug subscription sets, per-level debug synchronizers. |
| Functions and scheduled events | Function library tick, scheduled events by overworld game time. |
| Connections | `Connection.Tick` for every connection, cleanup of disconnected ones, player data save before removal, ticket withdrawal. |
| Clock | Game time increment, world clocks, world border, weather, periodic time sync. |
| Per level | Block scheduled ticks, fluid ticks, level tick, block-update flush, random ticks, block events, one light advancement round. |
| Block entities | Advance with the world; stop while frozen. |
| Players | Player tick, fake-player debug tick, idle kick. |
| Entity tracking | Build this frame's entity sync packets. |
| Autosave | Every 6000 ticks: snapshot chunks, background writes, `level.dat`, saved data, player data. |

The `runsNormally` flag comes from the tick-rate manager. Freezing stops world advancement and block entities, but connections, chunk scheduling, block-update delivery and light propagation keep running so the client does not look unresponsive.

## World model

Each dimension is a `PersistentServerLevel`:

- `ServerChunkCache` owns chunk holders, tickets and the load/simulation distance graph. Tickets are refcounted, so two players with overlapping view distances do not remove each other's load.
- `EntityManager` keeps the visible entity index and ticks entities when their chunk is in simulation range. Chunk unload moves entities to standby instead of deleting them.
- Block entities are collected through the game-layer bridge during chunk save and cleared on unload.
- `SimplePoiManager` answers village-style point-of-interest queries in memory.
- The light engine computes block and sky light; the server runs one propagation round per tick after block changes.

## Connections

`ConnectionAcceptor` replaces the Netty bootstrap with a `TcpListener` and a background accept thread. Each accepted client gets a `Connection` with its own read thread (`StartReadLoop`). The read thread decodes handshake, status and login packets directly; configuration and play packets are queued for the main thread and processed from `Connection.Tick`.

This means:

- there is no Netty event loop and no epoll/kqueue transport;
- each connection costs one read thread;
- packet handling for the play phase is serialized on the server main thread;
- writes go through the connection's write path and are flushed on shutdown.

`DedicatedServer` transitions a connection through status, login, configuration and game. Configuration sends the synchronized registries; game entry prepares spawn chunks and adds the player to the player list.

## Console, GUI and remote control

- **Terminal console.** `ReplConsole` reads commands on its own thread and posts them to the main loop. `--noconsole` disables it.
- **GUI.** On a desktop, `ServerGuiHost` runs Avalonia on the main thread while the server loop runs on a background thread. `--nogui` or bare `nogui` selects the headless path.
- **RCON.** `enable-rcon=true` starts the RCON listener. Commands execute synchronously on the main loop.
- **GS4 query.** `enable-query=true` starts the status query listener.
- **Management JSON-RPC.** `management-server-enabled=true` starts the HTTP/WebSocket listener. It can poll startup state before `Done` and exposes settings, players, game rules and state methods.

## Watchdog

`ServerWatchdog` starts with `InitServer`. `max-tick-time` is the threshold for a single tick; when the main thread exceeds it, the watchdog writes a thread dump and treats the server as hung. The value is clamped to at least 1 ms, so there is no disable value; raise it instead. The watchdog stops before the shutdown flush so a slow save is not reported as a hung tick.

## Autosave and shutdown

Autosave runs every five minutes:

1. Snapshot chunks on the main thread.
2. Hand region writes to background tasks, one per dimension.
3. Write `level.dat` and schedule saved data.
4. Save online player data.
5. Skip the next round if the previous write is still running.

`Stop`:

1. Stops accepting connections, the watchdog and the management listener.
2. Notifies management subscribers.
3. Stops RCON and query.
4. Saves player data, disconnects players with `Server closed`, flushes the kick packets.
5. Takes the world gate, waits for the autosave, deactivates chunk tickets, saves all chunks, synchronizes, writes saved data and `level.dat`.
6. Lets the base server stop.

`DedicatedServer shutdown flush finished` marks the completed flush.

## Limits

- No Netty, epoll or kqueue path; `use-native-transport` is accepted for parity but has no effect.
- Play-phase packet handling is single-threaded on the main loop. A slow packet handler stalls the tick.
- Region IO is serialized per storage; background writes do not make the main-thread snapshot free.
- Entity and block-entity persistence depend on the game-layer bridges being wired.
- The management listener is HTTP/WebSocket, not a full vanilla RPC compatibility layer. TLS uses the configured keystore; an unreadable keystore is a startup error, not a silent fallback to plain text.

See [Configuration](../Operating%20NacreCraft/configuration.md) for the server settings and [Diagnostics](../Operating%20NacreCraft/diagnostics.md) for the log lines this page references.
