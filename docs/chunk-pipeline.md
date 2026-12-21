# Chunk pipeline

This page follows a chunk from "a player is near this position" to "the client has the data and the block ticks". It covers tickets, levels, the generation scheduler, lighting and unloading. The generation stages themselves are in [World generation](./worldgen.md); the tick loop is in [Server runtime](./server-runtime.md).

## Levels, not distances

A chunk holder has a **ticket level**. Lower is closer to a ticket source:

| Level | Meaning |
| --- | --- |
| 31 (`EntityTickingLevel`) | Entities tick. |
| 32 (`BlockTickingLevel`) | Blocks and fluids tick. |
| 33 (`FullChunkLevel`) | Loaded to `FULL`, ready to send. |
| 34–41 | Generation dependency band; the chunk only needs the status listed in `ChunkLevel.AccumulatedDependencies`. |
| 41 (`MaxLevel`) | Outer edge of the load range. |
| Above 41 | Not loaded. |

Ticket levels propagate by +1 per neighbour step through a distance graph. The holder's level is therefore "how far from the nearest ticket source", and one ticket can load a whole square without issuing a ticket per chunk.

## Ticket types

`TicketType` defines the nine built-in tickets:

| Type | Timeout | Flags |
| --- | --- | --- |
| `player_spawn` | 20 ticks | loading |
| `spawn_search` | 1 tick | loading |
| `dragon` | none | loading, simulation |
| `player_loading` | none | loading |
| `player_simulation` | none | simulation, keep dimension active |
| `forced` | none | persist, loading, simulation, keep dimension active |
| `portal` | 300 ticks | persist, loading, simulation, keep dimension active |
| `ender_pearl` | 40 ticks | loading, simulation, keep dimension active |
| `unknown` | 1 tick | loading, can expire if unloaded |

`/forceload` uses `forced`, so those tickets survive a restart. `portal` also persists. The rest are created at runtime and disappear with the process.

## Player movement

`ServerChunkCache.UpdatePlayerTickets` issues tickets for a player:

- The loading ring covers `view-distance` chunks plus one access ring (`AccessRadius = 1`), because reaching `FULL` needs a 3×3 neighbourhood.
- The simulation ticket is placed at the player's chunk with level `EntityTickingLevel - simulation-distance`. Simulation distance is not capped by view distance; a smaller view distance only narrows what is loaded.
- On a move, only the ring that changed is updated. A chunk that leaves the old square and enters the new one nets to zero and keeps its ticket.
- Loading tickets are refcounted. Two players with overlapping view distances do not remove each other's ticket when one leaves.
- On disconnect, all of the player's tickets are withdrawn; otherwise chunks around the old position would stay loaded forever.

## From ticket to chunk

`ServerChunkCache.Tick` runs once per server tick:

1. `_stageScheduler.DiagnosticTick` and, every `PrioritySyncInterval`, `SyncPriorities` reorders waiting stage tasks after ticket levels converged.
2. `PurgeStaleTickets` drops timed-out tickets that are safe to release.
3. `RunAllUpdates` converges the simulation and loading distance graphs into holder levels.
4. Holders whose load task completed are merged into the loaded cache and the light queue.
5. The unload queue is drained with a budget proportional to its backlog.
6. Every 600 ticks, the `[gen]` diagnostic line is printed.

A holder that becomes load-wanted starts a `LoadAsync`. The chunk is advanced through the status chain by `ChunkStageScheduler`, which runs stages on the shared CPU pool. A stage that reads neighbours marks the 3×3 neighbourhood as in use, so a neighbour cannot unload underneath it.

The generate gate (`ProcessorCount - 2` permits) limits concurrent generation. Stage tasks are queued with a priority derived from the holder's ticket level; a task already running finishes its stage and re-enters the queue, so a reprioritisation lands before the next stage.

## Status and lighting

`ChunkStatusProcessor.ProcessToStatus` advances from the chunk's current status to the target. `ProcessChunk` records per-status timing and sets the chunk's status only when the stage was handled.

Lighting is separate from the status chain:

- `InitializeStageLight` prepares the light data for a chunk.
- Block changes mark positions dirty and enqueue light work.
- A dedicated light thread drains the queue in batches.
- `TickLight` advances one round per server tick after block changes.
- A chunk is not sent to a client until `IsLightReady` is true.

On unload, `ReleaseChunkLight` retracts queued data and marks every light section empty. Without this, the light engine's section tables grow with every chunk ever loaded.

## Unloading

Unloading is deferred and budgeted:

- A holder enters the unload queue when its ticket level leaves the load range.
- `IsSafeToUnload` refuses while a neighbour is reading the chunk, a stage is queued or running, a load is unfinished or light is pending.
- The unload queue drains `MinUnloadPerTick` plus a fraction of the backlog, so a moving player keeps up without a long stall.
- The chunk is written before it is removed. Ticket-driven automatic unloads go through `UnloadChunkInternal`; an explicit `UnloadChunk` requires the caller to have saved it.
- `ChunkUnloaded` fires after the light data is released and the loaded cache entry is removed.

The queue exists because a naive scan of every holder per tick is expensive, and because a chunk that is momentarily outside the range must not be dropped while a neighbour still reads it.

## View and simulation distance

`view-distance` sets the outer loading ring: chunks are generated and sent, but do not tick outside simulation distance. `simulation-distance` sets how far blocks, fluids, random ticks and entities advance.

The band between the two is intentionally "weak loading": chunks are in memory and visible, but their entities are standby in the entity index and their blocks do not tick. A chunk in that band still receives block updates and light, because the client must see a consistent world.

Changing either value affects the next ticket update for each player. Existing chunks converge through the distance graphs; they are not all dropped and reissued.

## Diagnostics

| Line | Meaning |
| --- | --- |
| `[gen] generating=... waiting=... gateFree=...` | Current generation concurrency, queue depth and free gate permits. |
| `[gen] done=+N total=N loaded=N pendingLight=N holders=N` | Chunks completed since the last report, total, loaded cache size, light backlog and holder count. |
| `[gen-stage] avg/max ms: ...` | Per-status timing over the last fifty chunks. |
| `/perf` stage table | Chunk scan/prepare/send costs inside the player tick. |

A steadily growing `holders` with a flat `loaded` count means holders are being created but not completing; check `waiting` and the gate. A growing `pendingLight` with a healthy generation rate means the light thread is the bottleneck.

## Limits

- There is no separate chunk storage layer for regions beyond `RegionFileStorage`; the loaded cache is in memory and region writes are asynchronous.
- Unload writes are synchronous per chunk; a large unload burst can stall the main thread even with the budget.
- The light engine is single-threaded. A large light backlog delays chunk sending, not generation.
- Structure generation needs the data pack and the injected template manager; a missing template makes a structure stage fail without stopping the chunk.
- The client receives chunk data but does not run this pipeline; its `ClientLevel` only stores what the server sends.

See [Storage](./storage.md) for the on-disk side and [World generation](./worldgen.md) for what each status computes.
