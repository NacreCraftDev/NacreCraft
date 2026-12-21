# World generation

NacreCraft generates terrain from the same data vocabulary as vanilla: noise settings, density functions, noise router parameters, biomes, carvers, configured and placed features, structures and dimension types. The data comes from the resource packs extracted from the jar; when a pack is missing, the server falls back to built-in constants for the overworld.

## Data inputs

| Registry / table | Source | Used for |
| --- | --- | --- |
| `NOISE` | `worldgen/noise/*.json` | Noise parameters sampled by the router. |
| `DENSITY_FUNCTION` | `worldgen/density_function/*.json` | The density tree that decides terrain solidity. |
| `NOISE_SETTINGS` | `worldgen/noise_settings/*.json` | Height range, sea level, default block and fluid, noise router, surface rules. |
| `MULTI_NOISE_BIOME_SOURCE_PARAMETER_LIST` | `worldgen/multi_noise_biome_source_parameter_list/*.json` | Climate parameter table used to place biomes. |
| `BIOME` | `worldgen/biome/*.json` | Biome effects, features, carvers, spawns. |
| `CONFIGURED_CARVER`, `CONFIGURED_FEATURE`, `PLACED_FEATURE` | matching `worldgen/` folders | Cave carving and decoration. |
| `STRUCTURE`, `STRUCTURE_SET`, `TEMPLATE_POOL`, `PROCESSOR_LIST` | matching `worldgen/` folders | Structure starts, placement and piece assembly. |
| `DIMENSION_TYPE`, `LEVEL_STEM` | `dimension_type/*.json` and the `dimensions` section of `worldgen/world_preset/*.json` | Dimension height, sky light, ceiling, generator and biome source. |

The server loads these in the registry-data stage before the registries freeze. See [Registries and bootstrap](./registries.md).

## Choosing the generator

`WorldPresets.Load(resourceManager, registryAccess, normal)` reads `worldgen/world_preset/normal.json` and registers every dimension stem under its id. `LevelStem` carries the dimension type, the chunk generator and the biome source.

For the overworld, the server takes the loaded stem's generator. If no preset was loaded, it builds a fallback:

```text
NoiseBasedChunkGenerator(
    MultiNoiseBiomeSource(parameter list or empty),
    NoiseGeneratorSettings.Overworld() or the loaded overworld settings)
```

The fallback path exists so a server without a jar still starts and generates terrain. It is not a substitute for a full data pack: biomes, features and structures are missing or reduced.

## The noise generator

`NoiseBasedChunkGenerator` is the main generator:

- **RandomState** is created once per world seed and cached for the session. The density tree and noise instances are expensive; rebuilding them per chunk would also make neighbouring chunks discontinuous.
- **NoiseChunk** is created per chunk and reused by the surface stage. A weak table avoids keeping it after the chunk unloads.
- **Aquifer / FluidPicker** decides lava, sea-level fluid and air. The fluid picker is the injection point for game-layer blocks; the kernel hardcodes none.
- **FillFromNoise** samples the density tree and streams blocks into the chunk, cell by cell, with corner samples reused inside a cell.
- **BuildSurface** applies the surface rules from the noise settings, sampling biomes just outside the chunk edge through the shared neighbour region.
- **ApplyCarvers** digs caves with the biomes' configured carvers. Liquid carving is merged into this stage.
- **ApplyBiomeDecoration** places structures first, then features, inside a 3×3 region with a write radius of one chunk.

The biome source is a `MultiNoiseBiomeSource` with a `NoiseRouterSampler` built from the settings' noise router. The End source takes its erosion noise from the same settings because its semantics differ from the overworld.

## Status pipeline

`ChunkStatusProcessor` advances a chunk through the vanilla status order. The current implementation handles:

| Status | Work |
| --- | --- |
| `EMPTY` | No generation work. |
| `STRUCTURE_START` | Assemble the structures this chunk hits from the structure sets. |
| `STRUCTURE_REFERENCES` | Scan a 17×17 neighbourhood for structure references covering the chunk. |
| `BIOMES` | Sample the biome source per 4×4×4 quart and write the biome palette. |
| `NOISE` | Call `FillFromNoise`. |
| `SURFACE` | Build the surface from the shared neighbour region. |
| `CARVERS` | Apply configured carvers. |
| `LIQUID_CARVERS` | Empty; liquid carving is merged into `CARVERS`. |
| `FEATURES` | Prime the final heightmaps, then place structures and features in the 3×3 region. |
| `LIGHT` | No work here; `ServerChunkCache.ProcessLight` runs lighting once the chunk is ready. |
| `SPAWN` | Placeholder; mob spawning is not wired into this stage. |
| `HEIGHTMAPS` | No separate work in 26.2; heightmaps are computed before `FEATURES`. |
| `FULL` | No generation work. |

`ProcessToStatus` advances one status at a time from the chunk's current status. `ProcessChunk` records per-status timing and prints an average/max line every fifty completed chunks (`[gen-stage]`).

## Features and structures

`ChunkGenerator.FeaturesPerStep` builds a stable per-step feature table from the possible biomes and their `Generation.Features`. Sorting by global index keeps placement consistent regardless of which chunk is the viewpoint, which is required for the same seed to produce the same terrain.

Structure handling is split between the status processor and `StructureFeatureManager`:

- starts are assembled from structure sets;
- references are collected over the neighbourhood;
- placement and piece assembly happen during `FEATURES`;
- `GameBootstrap.InjectStructureTemplates` supplies the template manager so jigsaw pieces can read `structure/<path>.nbt` from the data pack.

Without that injection, structure assembly would consume random numbers and then fail, leaving the world without jigsaw structures.

## Determinism

- The world seed is fixed at world creation and stored in `world_gen_settings.dat`.
- The density tree is derived from the seed; a per-chunk random cannot be the seed, or the first chunk to initialize would decide the terrain.
- Feature steps are ordered by global index.
- The decoration region has a fixed write radius, so a feature cannot write outside the same area on every run.

The same seed and data pack should therefore produce the same chunks. Differences between builds usually come from a changed data pack, a changed registry load order, or a feature that is not wired yet.

## Heightmaps and light

The final heightmaps (`OCEAN_FLOOR`, `WORLD_SURFACE`, `MOTION_BLOCKING`, `MOTION_BLOCKING_NO_LEAVES`) are primed before `FEATURES`, because feature placement and spawn-column lookups depend on them. Heightmaps then update incrementally on block changes.

Lighting is not computed inside the status machine. `ServerChunkCache.ProcessLight` runs it when the chunk is ready, and the server runs one light advancement round per tick after block changes. This keeps light off the generation thread and lets block changes batch their propagation.

## Limits

- `LIQUID_CARVERS` is intentionally empty.
- `SPAWN` is a placeholder; the mob-spawning subsystem is not part of this stage yet.
- The fallback generator produces terrain but not the full data-driven biome/feature set.
- Structure generation needs the data pack's structure series and the injected template manager.
- The client loads the same registries for rendering and prediction, but it does not load world presets or create chunks at startup.
