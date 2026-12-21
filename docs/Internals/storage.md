# Storage

World storage lives in `NacreCraft.Storage`. It owns the world directory layout, region files, chunk serialization, palettes, lighting storage, scheduled ticks, saved data and the server level abstraction. It deliberately does not reference `NacreCraft.Game`; game-layer data such as block entities and structure bridges enters through interfaces.

## World directory

The server world root is the program root, so `level-name=world` produces `<root>/world/`, not `<root>/worlds/world/`.

```text
world/
  level.dat
  level.dat.tmp            temporary during a save
  level.dat_old            reserved path constant; the current save writes tmp + replace
  session.lock             exclusive directory lock
  icon.png
  data/
    minecraft/
      world_gen_settings.dat
      world_clocks.dat
      <other saved data>.dat
  datapacks/
  dimensions/
    minecraft/
      overworld/region/r.<x>.<z>.mca
      the_nether/region/...
      the_end/region/...
  players/
    data/<uuid>.dat
    advancements/<uuid>.json
    stats/<uuid>.json
```

`LevelResource` also declares `generated/` and `resourcepacks/resources.zip`; the current writers do not create those paths.

Every dimension, the overworld included, is stored under `dimensions/<namespace>/<path>/`. This matches the vanilla 26.2 layout; there is no `region/` at the world root.

## level.dat

`LevelData` reads and writes the `Data` compound:

- `Version` / `DataVersion`, `LevelName`, `GameType`, `Time`, `LastPlayed`
- `spawn` with dimension, position, yaw and pitch
- `difficulty_settings` with difficulty, hardcore and locked
- `allowCommands`, `initialized`
- `ServerBrands`, `WasModded`, `dimensions` (written as an empty compound)

The seed is not in `level.dat`. `WorldGenSettingsData` stores it in `data/minecraft/world_gen_settings.dat`. Day-night time is managed by `world_clocks.dat`; `Time` in `level.dat` is the world game time.

Saving writes `level.dat.tmp` with compressed NBT and then replaces `level.dat` atomically. A corrupt `level.dat` refuses startup instead of being treated as a new world, which prevents the first autosave from overwriting the save.

**Compatibility note.** The current build writes `SharedConstants.WorldDataVersion`, which is 4903, matching vanilla 26.2. The DFU chain covers the upgrades from 1.20.2 (3448) through 26.2 (4903); do not assume saves outside that range round-trip unchanged. Back up a world before opening it with a different build.

## Region files

Chunks live in `r.<regionX>.<regionZ>.mca` under the dimension's `region/` directory.

- The file starts with two 4096-byte header sectors: 1024 offset/length entries and 1024 timestamps.
- Each chunk payload starts with a 5-byte header: a 4-byte length and a 1-byte compression id.
- A chunk too large for the internal sector allocation is written to an external `c.<x>.<z>.mcc` file and flagged in the MCA header.
- Reads use a `MemoryMappedFile` view when enabled; writes go through a `FileStream`, optionally with `WriteThrough` when `sync-chunk-writes` is on.
- The active compression is `region-file-compression` in `server.properties`: `gzip`, `deflate` (default), `none` or `lz4`. Compression id 127 (custom) is not implemented.

`IOWorker` serializes all region access through a priority queue. Multiple stores of the same chunk position are merged, so only the latest snapshot reaches disk. Reads, stores and bulk scans are exposed as async operations, and shutdown drains the queue.

## Chunk contents

`SerializableChunkData` converts a chunk to and from NBT and covers:

- section block states and biomes, stored as palettes over bit storage;
- heightmaps;
- block and fluid scheduled ticks;
- entities, stored inside the chunk's `entities` list;
- block entities, collected through the game-layer bridge;
- carving masks and structure starts/references;
- the chunk's `DataVersion` and status.

Without the game-layer bridge, a chunk is written without block entities. That is why the storage project exposes `IBlockEntityBridge` instead of referencing the game layer.

## Palettes and lighting

`NacreCraft.Storage.Paletted` provides the palette containers and bit storage used by chunk sections. The light engine is in `NacreCraft.Storage.Light`: block light and sky light are computed per section, propagated across chunk borders, and delivered through the light event listener. The server runs one light advancement round per tick after block changes; the client receives light through chunk packets.

## Saved data

`SavedDataStorage` reads and writes `data/<namespace>/<path>.dat` under the world root. A saved data type declares its id, codec and save schedule. `WorldGenSettingsData` and `WorldClocks` are the two entries the startup path depends on; command storage and other server state use the same mechanism.

Autosave runs every 6000 ticks (five minutes). It snapshots chunks on the main thread, hands region writes to background tasks, writes `level.dat`, schedules saved data and saves online player data. A second autosave is skipped while the previous write is still running.

## Player data

Player files live under `players/`:

- `players/data/<uuid>.dat` — the player's persisted state;
- `players/advancements/<uuid>.json` — reserved path for advancement progress;
- `players/stats/<uuid>.json` — reserved path for statistics.

Only `players/data` is written by the current build; the other two are declared in `LevelResource` but do not yet have a writer. Player state is written when a player disconnects and during autosave. The disconnect path writes the file before removing the player from the list, so a rejoin does not lose inventory or position.

## Level access and locking

`LevelStorage` maps a world name to a directory. `LevelStorageAccess` owns:

- `session.lock`, acquired through `DirectoryLock`, which prevents two processes from opening the same world;
- the per-dimension `SimpleRegionStorage` cache;
- the level data paths and the `level.dat` read/write helpers.

A failed lock acquisition is a startup error. `ReleaseTemporarilyAndRun` drops the lock around an operation that renames or moves the world directory, then reacquires it.

## POI

`SimplePoiManager` is an in-memory point-of-interest index used by village and iron-golem style queries in the current build. It is not a separate persisted region type; it is rebuilt from loaded chunk data.

## Limits and current state

- The storage layer writes the formats above, but not every vanilla subsystem is wired. Block entities and entities depend on game-layer bridges being injected.
- `level.dat` writes an empty `dimensions` compound; the dimension table comes from the world preset data pack, not from the save.
- Region compression id 127 is rejected.
- A world opened by a newer vanilla build may carry a `DataVersion` beyond the current fixer chain; back it up first.
- `session.lock` is the only concurrency guard. Do not run two servers against the same world directory.

See [World generation](./worldgen.md) for how chunks are produced and [Lifecycle](../Architecture/lifecycle.md) for when storage opens and flushes.
