# ModAPI — Events, content and capabilities

## Events

An event is a field on `ServerEvents`, `ClientEvents` or `NetworkEvents`. `Subscribe(Action<T>)` returns an `IDisposable` handle; dispose it to unsubscribe. Dispatch takes a snapshot of the subscriber list, so subscribing or unsubscribing inside a callback is safe. A callback that throws is logged with the event system's prefix and does not stop the others.

```csharp
var handle = ServerEvents.PlayerJoin.Subscribe(args => Log.Info($"join {args.Player.Name}"));
handle.Dispose();
```

| Group | Events |
| --- | --- |
| Server lifecycle | `Starting`, `Started`, `Stopping`, `Stopped`, `Tick`, `CommandRegister`, `CommandExecuted`, `SavedDataSaving` |
| Players | `PlayerJoin`, `PlayerLeave`, `PlayerDisconnect`, `PlayerHurt`, `PlayerDeath`, `PlayerChat`, `PlayerBlockBreak`, `PlayerUseBlock`, `PlayerUseItem`, `PlayerInteractEntity`, `PlayerPickItemFromBlock`, `PlayerPickItemFromEntity` |
| World | `ChunkLoaded`, `ChunkUnloaded`, `ChunkSaved`, `LevelTick`, `BlockChanged`, `BlockBroken`, `ItemDropped` |
| Client | `Tick`, `Join`, `Disconnect` |
| Network | `PacketReceived` |

An event argument that implements `INcCancellable` can be vetoed by setting `Cancelled`. `PlayerBlockBreak` is the common case: setting it skips the kernel break, so no state change, effects or drops happen. Cancellation is per event and is read back after every subscriber ran.

Subscribe in `main` for events that must see the start of the side, or in the client/server phase for code that needs a live side. The tables are ready before the kernel starts.

## Content

`NcContent.Register` fires once, after vanilla content and before the registries freeze. Subscribe in `main`; the callback runs on both sides.

```csharp
using NacreCraft.ModApi.Content;
using NacreCraft.Registry;

NcContent.Register.Subscribe(args =>
{
    args.RegisterBlock(Identifier.Parse("example:ruby_block"),
        NcBlockSettings.Create().Strength(3f, 6f).LightLevel(7));

    args.RegisterItem(Identifier.Parse("example:ruby"), new RubyItem());
});

public sealed class RubyItem : Item
{
    public override Identifier Id => Identifier.Parse("example:ruby");
}
```

- `RegisterBlock(id, settings)` is the common case. `NcBlockSettings` covers `Strength`, `LightLevel`, `RandomTicks`, `NoOcclusion`, `NoCollision`, state properties through `Property`, and default values through `DefaultState`.
- `RegisterBlock(id, block)` registers a `BlockBehaviour` subclass when a behavior callback needs an override.
- `RegisterItem(id, item)` registers an `Item` subclass.
- A duplicate id throws, and the block's or item's `Id` must equal the key.
- Block items are not supported yet: `BlockItem` is sealed and hardcodes the `minecraft:` namespace. A registered block can be placed with `/setblock` or worldgen, not from a survival item.
- `NcContent.IsOpen`, `RegisteredBlocks` and `RegisteredItems` report the registration window and what has been registered so far.

The subclass route names a kernel base class directly, and a state property comes from a kernel property object. A kernel rename can break those pieces even though the rest of the ModApi still compiles.

## Capability lookups

A capability lookup publishes a service for some blocks, items or entity types, and another mod queries it without knowing who provided it. A lookup is identified by a `namespace:path` string and is created on first `Get`.

```csharp
using NacreCraft.ModApi.Capability;

var lookup = NcBlockApiLookup<IEnergyStorage, object?>.Get("example:energy");

lookup.RegisterForBlocks((state, blockEntity, _) =>
    blockEntity is null ? null : new BatteryStorage(blockEntity), MyBlocks.Battery);

var storage = lookup.Find(level, pos, null);
```

| Lookup | Registration | Query |
| --- | --- | --- |
| `NcBlockApiLookup<TApi, TContext>` | `RegisterForBlocks`, `RegisterForBlockEntities`, `RegisterFallback` | `Find(BlockState, BlockEntity?, context)`, `Find(NcLevel, BlockPos, context)` |
| `NcItemApiLookup<TApi, TContext>` | `RegisterForItems`, `RegisterFallback` | `Find(ItemStack, context)` |
| `NcEntityApiLookup<TApi, TContext>` | `RegisterForTypes`, `RegisterFallback` | `Find(Entity, context)` |

A provider returning null means "this one does not expose the service", not an error. A duplicate registration throws. Registration is an init-time action; querying is safe from any callback. The provider delegates receive the kernel object being queried, so a capability implementation can be as thin or as stateful as the service needs.
