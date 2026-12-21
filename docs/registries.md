# Registries and bootstrap

NacreCraft uses the vanilla registry model: a registry has an `Identifier` key, elements are registered by id, entries can be frozen, and tags bind names to sets of elements. The implementations live in `NacreCraft.Registry`; the data-driven loader lives in `NacreCraft.Resources`.

## Registry shapes

`BuiltInRegistries` declares every built-in registry as a static field. There are three shapes:

| Shape | Behavior |
| --- | --- |
| `MappedRegistry<T>` | Writable, id-indexed, freezes into an immutable lookup. |
| `DefaultedRegistry<T>` | Same, plus a default element returned for an unknown id (`air` for blocks/items, `plains` for biomes, and so on). |
| `Registry<object>` | A weakly typed registry used where the Registry project cannot reference the Game layer type. The loader boxes the strongly typed element into it. |

The object-keyed registries are a layering compromise, not a design goal. They are used for density functions, noise settings, multi-noise parameter lists and a few others.

## The bootstrap sequence

Startup fills the registries in three passes.

### 1. Game bootstrap before data load

`GameBootstrap.BootstrapBeforeDataLoad` registers everything that decoded data refers to by name or id:

- blocks and their states, fluids, items;
- entity types and their default attributes;
- attributes, mob effects, potions and consume effects;
- particles, damage types, enchantment value/effect tables;
- carvers, features, placement modifiers, structure types, piece types, processor types and pool element types;
- command argument types, permissions, dialog types and slot sources;
- the ticket types and debug subscriptions needed before freeze.

The exact order is deliberate: a codec that dispatches on a type name needs the type registered before any JSON that names it is decoded. The step logs a `[bootstrap] <group> <ms>` line per group.

`DataComponents.Bootstrap` runs before this pass and registers the component codecs that item and block JSON depend on.

### 2. Data-driven load

`RegistryDataLoader.Load` scans `data/<namespace>/<registry path>/*.json` for each declared `RegistryData`:

1. Every file is parsed in parallel with `JsonElementOps`.
2. A standalone holder is created for every element before any decoding, so an element that references a later one resolves to an unbound holder instead of failing.
3. Decoding runs in parallel. Registry references are already holder lookups, so decoding writes no registry state.
4. Registration runs on one thread, in queue order. A failed element is recorded and its holder is removed so freeze does not report an unbound entry.

The server declares the noise, density function, carver, feature, biome, noise settings, dimension type, structure series, chat type, trim, jukebox and enchantment registries. The client declares the subset it needs for rendering and prediction, with the same element order.

A single bad element does not abort the batch. The log reports `Registry data loaded: N elements, M errors` and each error is a warning line.

### 3. Game bootstrap after data load and freeze

`GameBootstrap.BootstrapAfterDataLoad` fills what needs decoded data, including chunk-section listener registries and the structure template manager. Then `Bootstrap.BootStrap`:

- touches `GameEvent` so its type initializer registers before the freeze;
- calls `BuiltInRegistries.BootStrap`;
- calls `ValidateRegistries`, which reflects over every static registry field, invokes `Freeze`, counts entries, and logs:

```text
Registry validation complete: 121 registries, 6858 entries, 32 empty
Empty registries (32): minecraft:...
```

The counts depend on the data pack; the 121/6858/32 sample is a server started without a jar. An empty registry is not fatal, but it names a subsystem that never registered its entries. The line is the quickest way to spot a missing bootstrap step.

## Registry access and tags

`BuiltInRegistries.CreateRegistryAccess` reflects over the static registry fields and returns an immutable `RegistryAccess`. It is created after the game bootstrap and before the data load; it holds the registry objects, so entries added later are visible and the freeze applies to the same instances.

Tags are loaded after freeze:

1. `ReloadableServerResources.LoadResources` registers `TagsReloadListener`.
2. The listener scans `tags/<category>/` for block, item, entity type, fluid, game event and biome tags.
3. `TagManager.BindAll` binds each tag set to the frozen registry.

A reload (`/reload`) clears the tag manager, rescans and rebinds. Registry elements themselves are not reloaded; a data pack that adds elements needs a restart.

## Mod content

Mods add content through `NcContent.Register`, which ModApi opens from a Mark on `GameBootstrap.BootstrapAfterDataLoad`:

- the window is open only during the callback;
- block and item ids are checked against the built-in registry and against earlier registrations;
- a block's default state is built before registration so the palette container factory sees every state;
- after the callback the window closes and the registry freeze follows.

This is the only content extension point. Adding a new registry type or a new element kind is a kernel change, not a mod capability.

## Codec dispatch

Most decoded elements are polymorphic. A registry entry often names a type (`type: minecraft:noise`) whose codec is looked up in a dispatch registry such as `DENSITY_FUNCTION_TYPE`, `BIOME_SOURCE`, `STRUCTURE_TYPE` or `BLOCK_TYPE`. That is why the bootstrap registers type tables before the data load: a missing type makes the whole element fail to decode, not just one field.

`RegistryOps` supplies the lookup context to codecs. It resolves `Identifier` and `ResourceKey` references through the registry access and is shared by the JSON and NBT paths.

## Limits

- Registries freeze once. A late `Register` throws.
- Duplicate ids are rejected; content registration checks both the built-in registry and its own set.
- The object-keyed registries expose `object` at the type level; callers must cast. This is a current layering limit, not an API promise.
- `/reload` reloads tags and pack resources, not registry elements or code.
- A missing dispatch type is reported as an element error and does not stop the rest of the batch.

See [World generation](./worldgen.md) for how the loaded worldgen registries are consumed.
