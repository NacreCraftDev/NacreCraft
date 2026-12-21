# DataFixer

NacreCraft carries a C# adaptation of Mojang's DataFixerUpper (DFU). It upgrades saved data from one `DataVersion` to another by rewriting typed data trees, not by hand-editing files.

The storage layout that carries these versions is in [Storage](./storage.md).

## Model

DFU is type-directed:

- **`Dynamic<T>`** wraps a value with a `DynamicOps<T>` carrier. The carrier decides whether the value is NBT, JSON or something else.
- **`Type<T>` / `TypeFamily`** describe the shape: products, sums, lists, constants, named fields, tagged choices, hooks, recursion points and checks.
- **`Schema`** is one version of the type universe. It owns the templates and the parent link used to derive it from the previous schema.
- **Optics** (`TypedOptic`, `FieldFinder`, `OpticFinder`, `FamilyOptic`) address nested fields of a typed value.
- **`TypeRewriteRule`** composes the rewrites. A **`DataFix`** is one fix with a version and a rule.

The framework does not depend on NBT. The game layer supplies NBT ops and builds a `DataFixerBuilder`, adds schemas and fixes, and calls `Build().Fixer()`.

## Building a fixer

`DataFixerBuilder`:

1. Accumulates schemas by version and sub-version. A schema's parent is the previous schema, so type families chain automatically.
2. Accumulates fixes in version order.
3. Builds a `DataFixerUpper` that can `Update(type, input, fromVersion, toVersion)`.

`DataFixerUpper.Update` reads the input with the `fromVersion` type, applies every fix whose version is in the range, and re-encodes with the `toVersion` type. If the versions are equal, it returns the input unchanged.

A schema lookup for a version above the newest registered schema returns the newest schema. No fixes for later versions run.

## The game fixer

`GameDataFixers.BuildV1_21Fixer` is the production data fixer entry point; `GameDataFixers.BuildWorldFixers` builds the data fixer and the matching file fixer from the same schema chain. The chain keeps the `v99` and `v2505` foundation schemas, then registers the 1.20.2 (3448) through 26.2 (4903) schemas and fixes in vanilla order. It covers the 1.20.x–1.21.x data changes (memory expiry, attribute/block/item/enchantment renames, decorated-pot fields, projectile stored items, trial spawner and pale oak/creaking additions, equipment, tooltips, food/consumables and more) plus the 26.x additions (Happy Ghast, copper golem, shelf, mannequin, nautilus, sulfur cube, game rules and options). The file-level fixer registers seven fixes for resource-pack location, dimension/player/level storage layout, obsolete files, generated structures and spectator chunk generation in hardcore worlds.

The fixer is built once in `ServerMain.Run` and passed to `DedicatedServer`, which hands it to chunk storage, saved data, player data and the world upgrader.

## Where it runs

| Data | Path |
| --- | --- |
| `level.dat` | `DataFixTypes.Level`, via `FileFixerUpper` |
| Chunks | `DataFixTypes.Chunk`, through `SimpleRegionStorage` and `RegionFileStorage` |
| Entities | `DataFixTypes.EntityChunk` |
| Player data | `DataFixTypes.Player` |
| Saved data | the type declared by the saved-data class |
| Structures | `DataFixTypes.Structure` |
| World generation settings | `DataFixTypes.WorldGenSettings` |
| POI | `DataFixTypes.PoiChunk` |

`DataFixTypes.UpdateToCurrentVersion` adds the `DataVersion` field to the output. The current version comes from `SharedConstants.WorldDataVersion`.

The file-fix layer (`Game/Util/FileFix`) runs before the data fixes when a world directory needs a layout migration, for example moving `level.dat` content into saved-data files. `WorldUpgrader` walks region files and reports progress through the upgrade status types.

## Current version range

`GameDataFixers.CurrentDataVersion` is 4903, matching `SharedConstants.WorldDataVersion` for Minecraft 26.2; the compatibility alias `GameDataFixers.V1_21_VERSION` carries the same value. A save written by this build carries 4903. The registered chain covers the retained foundation schemas and 1.20.2 (3448) through 26.2 (4903).

Because the schema lookup clamps to the newest registered schema, a save newer than 4903 is read with the newest schema and receives no fixes for versions after 4903. Fields that schema does not know may be dropped. Always back up a world before opening it with a different build or a newer vanilla version.

## Adding a fix

1. Add a schema only if the type shape changed; otherwise reuse the parent with a `Same` schema.
2. Write the `DataFix` against the output schema.
3. Register the fix in `GameDataFixers.BuildWorldFixers` in version order.
4. Add a round-trip test: old tag → fixer → expected tag.
5. If the fix affects a file layout rather than a data shape, use the file-fix layer instead.

A fix that returns `TypeRewriteRule.Nop()` is skipped by the rule combiner. A fix registered above the builder's target version is warned about and not applied.

## Limits

- The chain stops at 4903 (26.2). There are no fixes for later vanilla versions.
- The advanced rule optimization (`Result.Optimize`) is a placeholder; rules are not optimized in parallel.
- The DFU core registers no schema or fix by itself. A caller that never builds a fixer gets a `NoOpDataFixer` and no upgrades.
- Data fixes rewrite data shapes, not file names or directory layout. Those belong to the file-fix layer.
- A malformed tag can still fail the typed read; the caller reports it and either keeps the original value or refuses the load.

See [Storage](./storage.md#leveldat) for the on-disk version fields and [Registries and bootstrap](./registries.md) for the data-driven content that a fix may have to preserve.
