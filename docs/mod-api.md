# NacreCraft-ModApi Reference

`NacreCraft.ModApi` is the API surface NacreCraft exposes to mods. It has two identities: for you it is an API library; for itself it is an ordinary mod (`id` is `nacrecraft-modapi`, shipping its own `ncmod.json` and injection probes).

This file grows as the API grows. For architectural background, differences from Fabric, and how to write a mod, see [modding-guide.md](modding-guide.md).

- Assembly: `NacreCraft.ModApi.dll`

- Dependencies: `NacreCraft` (the main library), `NacreCraft.Game`

The public surface is split into five namespaces:

| Namespace | Contents | Notes |
| --- | --- | --- |
| `NacreCraft.ModApi.Wrapper` | Event and subscription class `NcEvent<T>`, `Nc*` facades, `Nc*` object handles | Wrapper layer; kernel types appear only where the purity policy whitelists them |
| `NacreCraft.ModApi.Content` | Content registration: `NcContent`, `NcBlockSettings` | API layer; content base classes are extension points, not wrapped handles |
| `NacreCraft.ModApi.Network` | Custom payload channels: `NcNetworking`, `NcChannel` | API layer; raw byte payloads |
| `NacreCraft.ModApi.Extension` | `[Inject]` / `[Mixin]` annotations | Extension points; rules bind to kernel class and method names |
| `NacreCraft.ModApi.Internal` | Injection probes | Do not reference directly |

The root namespace `NacreCraft.ModApi` contains only the entry class `ModApiEntry`. `Wrapper` and `Extension` are two parallel routes; for how to choose, see [modding-guide.md 2.10](modding-guide.md#210-two-routes-wrapper-layer-and-extension-points).

***

## 1. Quick start

```csharp
using NacreCraft.ModApi.Wrapper;

public sealed class MyModEntry
{
    public Task Init()
    {
        //subscription returns a handle; disposing it unregisters
        var handle = ServerEvents.Tick.Subscribe(args =>
            Log.Info($"tick {args.TickCount}"));

        ServerEvents.CommandRegister.Subscribe(args =>
            args.Register("mymod", "my mod command", builder =>
                builder.Executes(context =>
                {
                    context.GetSource().SendSuccess("hi");
                    handle.Dispose();          //you can also do something else with the handle
                    return 1;
                })));

        return Task.CompletedTask;
    }
}
```

In `ncmod.json`, point `entry` at this class and leave `hooks` empty — the events below are all provided by ModApi's own probes.

***

## 2. Events

All events live under `NacreCraft.ModApi.Wrapper`; after `using NacreCraft.ModApi.Wrapper;` they are available.

### 2.1 Summary table

| Event                           | Args type              | Trigger                                                   | Side   | ModApi hook point                                        |
| ------------------------------- | ---------------------- | --------------------------------------------------------- | ------ | -------------------------------------------------------- |
| `ServerEvents.Tick`             | `ServerTickArgs`       | every tick of the server main loop                        | server | `DedicatedServer::Tick` (Mark)                           |
| `ServerEvents.Starting`         | `ServerPhaseArgs`      | the server begins booting; the world is not loaded yet    | server | `DedicatedServer::InitServer` (Mark)                     |
| `ServerEvents.Started`          | `ServerPhaseArgs`      | main loop started, after `Done (x.xxxs)!` is printed      | server | `MinecraftServer::Run` (Mark)                            |
| `ServerEvents.Stopping`         | `ServerPhaseArgs`      | server begins shutting down; players are about to be disconnected | server | `DedicatedServer::Stop` (Mark)                    |
| `ServerEvents.Stopped`          | `ServerPhaseArgs`      | the main loop has exited; shutdown flush already finished | server | after `MinecraftServer::Run` returns (`ServerProbe`, CallSite) |
| `ServerEvents.CommandRegister`  | `CommandRegisterArgs`  | all built-in commands have been registered                | server | `EffectCommand::Register` call site (CallSite)           |
| `ServerEvents.PlayerJoin`       | `PlayerJoinArgs`       | the join packet sequence has been sent                    | server | `PlayerList::PlaceNewPlayer` call site (CallSite)        |
| `ServerEvents.PlayerLeave`      | `PlayerLeaveArgs`      | player removed from the online list                       | server | `PlayerList::RemovePlayer` call site (CallSite)          |
| `ServerEvents.PlayerDisconnect` | `PlayerDisconnectArgs` | disconnect packet sent and connection closed              | server | `ServerPlayer::Disconnect` call site (CallSite)          |
| `ServerEvents.PlayerHurt`       | `PlayerHurtArgs`       | damage actually dealt                                     | server | `PlayerList::HurtPlayer` call site (CallSite)            |
| `ServerEvents.PlayerDeath`      | `PlayerDeathArgs`      | immediately after health resets to zero                   | server | `PlayerList::RespawnPlayer` call site (CallSite)         |
| `ServerEvents.EntityDeath`      | `EntityDeathArgs`      | any living entity death flow completed                    | server | `LivingEntity::TriggerDeath` call site (CallSite)        |
| `ServerEvents.PlayerChat`       | `PlayerChatArgs`       | after the chat broadcast                                  | server | `ServerGamePacketListenerImpl::HandleChat` call site (CallSite) |
| `ServerEvents.ChunkLoaded`      | `ChunkLoadedArgs`      | chunk enters memory for the first time                    | server | `ServerChunkCache::set_ChunkLoaded` assignment site (CallSite) |
| `ServerEvents.ChunkUnloaded`    | `ChunkUnloadedArgs`    | chunk leaves memory                                       | server | `ServerChunkCache::set_ChunkUnloaded` assignment site (CallSite) |
| `ServerEvents.ChunkSaved`       | `ChunkSavedArgs`       | snapshot taken before the chunk is written to disk        | server | `ServerChunkCache::set_ChunkSaveSink` assignment site (CallSite) |
| `ServerEvents.CommandExecuted`  | `CommandExecutedArgs`  | a command finished running; syntax errors and permission denials count too | server | `CommandManager::Execute` (CallSite) |
| `ServerEvents.CommandResponse`  | `CommandResponseArgs`  | a command source wrote feedback through `SendSuccess` or `SendFailure` | server | `CommandSourceStack::SendSuccess` / `SendFailure` call sites (CallSite) |
| `ServerEvents.LevelTick`        | `LevelTickArgs`        | level tick, once per loaded level per tick                | server | `PersistentServerLevel::Tick` (CallSite)                 |
| `ServerEvents.SavedDataSaving`  | `SavedDataSavingArgs`  | saved data written to disk, one step later than chunk saving | server | `SavedDataStorage::ScheduleSave` (CallSite)          |
| `ServerEvents.BlockChanged`     | `BlockChangedArgs`     | block state changed, about to sync to clients             | server | `IBlockUpdateSink::BlockChanged` (CallSite)              |
| `ServerEvents.BlockBroken`      | `BlockBrokenArgs`      | block broken; player mining and redstone self-destruction both count | server | `ServerBlockUpdates::BreakBlock` (CallSite) |
| `ServerEvents.ItemDropped`      | `ItemDroppedArgs`      | dropped item entity spawned, including block-break drops and cooking products | server | `ServerBlockUpdates::SpawnDrop` (CallSite) |
| `ServerEvents.PlayerBlockBreak` | `PlayerBlockBreakBeforeArgs` | a player is about to break a block; **cancellable** | server | `ServerBlockUpdates::BreakBlock` (CallSite) |
| `ServerEvents.PlayerUseBlock`   | `PlayerUseBlockArgs`   | the use-item-on-block packet has been handled          | server | `ServerGamePacketListener::HandleUseItemOn` (CallSite) |
| `ServerEvents.PlayerUseItem`    | `PlayerUseItemArgs`    | the use-item packet has been handled                  | server | `ServerGamePacketListener::HandleUseItem` (CallSite) |
| `ServerEvents.PlayerInteractEntity` | `PlayerInteractEntityArgs` | the interact packet has been handled        | server | `ServerGamePacketListener::HandleInteract` (CallSite) |
| `ServerEvents.PlayerPickItemFromBlock` | `PlayerPickItemFromBlockArgs` | the pick key was used on a block; the hotbar switch already happened | server | `ServerGamePacketListener::HandlePickItemFromBlock` (CallSite) |
| `ServerEvents.PlayerPickItemFromEntity` | `PlayerPickItemFromEntityArgs` | the pick key was used on an entity; reports the request | server | `ServerGamePacketListener::HandlePickItemFromEntity` (CallSite) |
| `NetworkEvents.PacketReceived`  | `PacketReceivedArgs`   | every inbound packet queued to a handler, including handshake and status phases | both   | `PacketProcessor::ScheduleIfPossible` and `HandleNow` (CallSite) |
| `ClientEvents.Tick`             | `ClientTickArgs`       | every tick of the client main loop                        | client | `MinecraftClient::GameTick` (Mark)                       |
| `ClientEvents.Join`             | `ClientJoinArgs`       | the login packet has been applied and the client entered the world | client | `ClientGamePacketListener::HandleLogin` (CallSite) |
| `ClientEvents.Disconnect`       | `ClientDisconnectArgs` | the server closed the connection in the login, configuration or play phase | client | `ClientLoginPacketListener::HandleDisconnect` and `ClientCommonPacketListener::HandleDisconnect` (CallSite) |
| `ClientEvents.EntityAdded`      | `ClientEntityAddedArgs` | a server-sent entity was stored by the client level      | client | `ClientLevel::AddEntity` (CallSite)                     |

Ordering of player events: death is nested inside the hurt flow, so `PlayerDeath` precedes the corresponding `PlayerHurt`; for a player death `EntityDeath` fires first, inside `PlayerList::HurtPlayer`, and `PlayerDeath` follows once the hurt call returns; `PlayerLeave` and `PlayerDisconnect` are two different things — the former means removal from the online list (even after `/kick` it only fires once the connection drops), the latter means the connection drop itself, and the two are not guaranteed to appear in pairs.

### 2.2 Subscribing and unregistering

```csharp
IDisposable Subscribe(Action<T> handler)
```

- Subscribing to the same event multiple times delivers notifications in subscription order.

- Dispatch takes a snapshot of the callback list, so subscribing or unregistering from inside a callback does not affect the current dispatch.

- **Handler exceptions are isolated**: a throwing callback is logged (`NacreCraft-ModApi event handler exception`) and dispatch continues with the remaining handlers. A mod can never take down the kernel thread it is called on, nor suppress other mods' callbacks.

- Without unregistering it stays effective forever; mods provide no unload mechanism, so manual unregistration is usually unnecessary.

### 2.3 Cancellation

Cancellation exists as a mechanism and ships Bukkit-style: an args type implements `INcCancellable` (a single `bool Cancelled { get; set; }`), any handler sets `Cancelled = true`, and the injection probe reads the verdict back after dispatch and skips the kernel's original call.

`ServerEvents.PlayerBlockBreak` is the only cancellable event today: cancelling skips the kernel break entirely, so no state change, effects or drops happen. Every other event is a post-hoc observation; changing the args there has no effect on the kernel.

### 2.4 Args types

**`ServerTickArgs`**

| Property    | Type   | Notes                                |
| ----------- | ------ | ------------------------------------ |
| `TickCount` | `long` | tick count since this launch, starting at 1 |

Note this is counted by ModApi itself, not the kernel's `TickCount`.

**`ClientTickArgs`**

| Property    | Type   | Notes                           |
| ----------- | ------ | ------------------------------- |
| `TickCount` | `long` | same as above, counted independently on the client side |

**`ServerPhaseArgs`**

| Property | Type     | Notes                                                |
| -------- | -------- | ---------------------------------------------------- |
| `Phase`  | `string` | phase name, one of `starting` / `started` / `stopping` / `stopped` |

The field duplicates the event itself; it is kept so logging can use one uniform format. `Starting` fires before the world is loaded, `Stopped` after the main loop has exited and the shutdown flush has finished — only pure in-memory work belongs in a `Stopped` callback.

**`CommandRegisterArgs`**

| Member                               | Type                                    | Notes            |
| ------------------------------------ | --------------------------------------- | ---------------- |
| `Dispatcher`                         | `CommandDispatcher<CommandSourceStack>` | the kernel's command dispatcher |
| `Register(name, description, build)` | method                                  | register a command and record it in the ledger, see 3.1 |

**`PlayerJoinArgs`**

| Property      | Type           | Notes                                          |
| ------------- | -------------- | ---------------------------------------------- |
| `Player`      | `NcPlayer` | the player who just joined; join packets already sent, state is safe to read |
| `ProfileName` | `string`       | player name                                    |

**`PlayerLeaveArgs`**

| Property  | Type           | Notes                                 |
| --------- | -------------- | ------------------------------------- |
| `Player`  | `NcPlayer` | the leaving player, no longer in the online list at this point |
| `Removed` | `bool`         | whether actually removed; `false` on repeated removal |

**`PlayerDisconnectArgs`**

| Property | Type           | Notes                                 |
| -------- | -------------- | ------------------------------------- |
| `Player` | `NcPlayer` | the disconnected player               |
| `Reason` | `string`       | disconnect reason; plain text when given as a component |

The disconnect packet has been sent and the connection closed; sending packets to this player now has no effect.

**`PlayerHurtArgs`**

| Property   | Type            | Notes                                        |
| ---------- | --------------- | -------------------------------------------- |
| `Player`   | `NcPlayer`  | the player who was hurt                      |
| `Attacker` | `NcPlayer?` | the player who dealt the damage; `null` for environmental and command damage |
| `Amount`   | `float`         | damage amount this time                      |

Does not fire during invulnerability frames or after death (the kernel's `Hurt` returns `false`).

**`PlayerDeathArgs`**

| Property   | Type            | Notes                          |
| ---------- | --------------- | ------------------------------ |
| `Player`   | `NcPlayer`  | the player who died            |
| `Attacker` | `NcPlayer?` | the killer; `null` when there is none |

The kernel resets immediately after health reaches zero, so when the event fires the player is already at full health at the respawn point; the coordinates and drops at the moment of death are not available.

**`EntityDeathArgs`**

| Property | Type       | Notes                                              |
| -------- | ---------- | -------------------------------------------------- |
| `Entity` | `NcEntity` | the living entity whose death flow has completed   |

Fires for every `LivingEntity`, players included. It runs after the kernel's death flow (`Die` loot and the entity's own `Died` callbacks) returns; the entity handle still reads `EntityId`, `Uuid`, `TypeId` and coordinates. `NcEntity` is a read-only handle with `EntityId`, `Uuid`, `TypeId`, `X`, `Y`, `Z`, `IsPlayer`, and `Player` (non-null only when the entity is a player). For a player, this event fires before `PlayerDeath`.

**`PlayerChatArgs`**

| Property     | Type     | Notes                |
| ------------ | -------- | -------------------- |
| `SenderName` | `string` | sender name          |
| `Message`    | `string` | plain-text message   |

This event is a **read-only notification**: the original method has already broadcast the message, so changing `Message` here has no effect.

**`ChunkLoadedArgs`** **/** **`ChunkUnloadedArgs`** **/** **`ChunkSavedArgs`**

The three events share the same args shape:

| Property | Type  | Notes              |
| -------- | ----- | ------------------ |
| `X`      | `int` | chunk coordinate X |
| `Z`      | `int` | chunk coordinate Z |

The easiest one to get wrong is `ChunkSaved`: the kernel requires this callback to **take the snapshot synchronously**, while serialization and disk writes are done asynchronously by the kernel itself. So time-consuming work in this callback directly slows down chunk unloading, and destructive operations (removing blocks, changing inventories) should not go here either — it only promises the snapshot moment.

When `ChunkUnloaded` fires the block entities have already been cleaned up along with the chunk; if you want to read blocks, use `ChunkSaved` (which cannot access blocks either) or an earlier point.

**`CommandExecutedArgs`**

| Property  | Type                   | Notes                                 |
| --------- | ---------------------- | ------------------------------------- |
| `Command` | `string`               | raw command text; chat commands carry no leading slash |
| `Result`  | `int`                  | command return value; 0 means failure or denial |
| `Source`  | `CommandSourceStack?`  | command source; `null` on the player-overload path |
| `Player`  | `NcPlayer?`        | the player who issued the command; `null` when issued from the console |

The event fires **after** the command finishes; it cannot change execution. Syntax errors and permission denials also come through here; use `Result` to tell them apart. Commands a player sends from the chat bar go through the `Execute(ServerPlayer, string)` overload, where the kernel builds the command source internally, so in that case `Source` is `null` and only `Player` is set.

**`CommandResponseArgs`**

| Property          | Type        | Notes                                                              |
| ----------------- | ----------- | ------------------------------------------------------------------ |
| `Player`          | `NcPlayer?` | player behind the source; `null` for the console and command blocks |
| `SenderName`      | `string`    | source name                                                        |
| `PermissionLevel` | `int`       | source permission level, 0 to 4                                    |
| `IsSuccess`       | `bool`      | `true` for `SendSuccess`, `false` for `SendFailure`                |
| `Message`         | `string`    | plain-text feedback written to the source                          |

Fires once per feedback call, after the original write runs, so the source still sends exactly what it would without ModApi; the event is an observation point. Both methods are hooked at their `CommandSourceStack` call sites, and the replay is virtual, so `ServerCommandSource` keeps its chat-packet or log route. The source itself is not exposed as a kernel object; the event describes it through the fields above.

**`LevelTickArgs`**

| Property       | Type                    | Notes                                        |
| -------------- | ----------------------- | -------------------------------------------- |
| `Level`        | `NcLevel`               | the level advanced this tick                 |
| `RunsNormally` | `bool`                  | whether it advanced normally; `false` during `/tick freeze` |

Fires once per loaded level per tick, so a multi-level world receives several per tick. The trigger point is after the level tick **has completed**; it is an observation point, not an interception point.

**`SavedDataSavingArgs`**

Carries no data of its own. The table is reached through `NcStorage` (see [4.8](#48-storage)); the event marks the moment a synchronous flush has completed (world clock, game rules, world border data).

This is a different path from `ServerEvents.ChunkSaved`: the chunk one only takes a snapshot and writes asynchronously, whereas this one fires after a synchronous write completes.

**`BlockChangedArgs`**

| Property | Type         | Notes                       |
| -------- | ------------ | --------------------------- |
| `Pos`    | `BlockPos`   | position of the changed block |
| `State`  | `BlockState` | block state after the change  |

The state has already been written to the chunk and is about to sync to clients, so the change itself cannot be modified here. Redstone components changing their own state in behavior callbacks also exit through this path; it is high-frequency, so do not do time-consuming work in the callback.

**`BlockBrokenArgs`**

| Property | Type            | Notes                                      |
| -------- | --------------- | ------------------------------------------ |
| `Pos`    | `BlockPos`      | position of the broken block                |
| `Player` | `NcPlayer?` | the breaker; `null` for non-player causes such as redstone |

Fires only when the block is actually replaced; empty positions and rejected breaks do not trigger it. Break effects and drops have already been handled, so what you read in the event is the result.

**`ItemDroppedArgs`**

| Property | Type        | Notes                   |
| -------- | ----------- | ----------------------- |
| `Pos`    | `BlockPos`  | where the dropped item appeared |
| `Stack`  | `ItemStack` | the dropped item stack   |

Block-break drops and campfire cooking products both go through here. An empty item stack spawns no entity, so there is no event.

**`PlayerBlockBreakBeforeArgs`**

| Property    | Type        | Notes                          |
| ----------- | ----------- | ------------------------------ |
| `Player`    | `NcPlayer`  | the player breaking the block  |
| `Pos`       | `BlockPos`  | position of the target block   |
| `Cancelled` | `bool`      | set to `true` to skip the break |

Fires before the kernel writes anything, so the world still shows the old block inside the callback. It only covers player-initiated breaks; redstone and other causes still go through `BlockBroken`.

**`PlayerUseBlockArgs`**

| Property  | Type        | Notes                                      |
| --------- | ----------- | ------------------------------------------ |
| `Player`  | `NcPlayer`  | the player using the block                 |
| `Pos`     | `BlockPos`  | the clicked block                          |
| `Face`    | `Direction` | the clicked face                           |
| `OffHand` | `bool`      | whether the off hand was used              |

Fires after the kernel handled the packet, so the interaction has already happened.

**`PlayerUseItemArgs`**

| Property  | Type     | Notes                                                       |
| --------- | -------- | ----------------------------------------------------------- |
| `Player`  | `NcPlayer` | the player using the item                                 |
| `ItemId`  | `string` | item id read before use, so a consumed stack is still named |
| `OffHand` | `bool`   | whether the off hand was used                               |

Does not fire when the hand is empty; the kernel returns without doing anything in that case.

**`PlayerInteractEntityArgs`**

| Property    | Type     | Notes                                     |
| ----------- | -------- | ----------------------------------------- |
| `Player`    | `NcPlayer` | the player interacting                  |
| `EntityId`  | `int`    | network id of the target entity           |
| `OffHand`   | `bool`   | whether the off hand was used             |
| `Secondary` | `bool`   | whether it was the secondary action       |

The kernel currently only plays the swing animation here, so the event reflects the client's intent rather than a completed interaction.

**`PlayerPickItemFromBlockArgs`**

| Property      | Type       | Notes                                            |
| ------------- | ---------- | ------------------------------------------------ |
| `Player`      | `NcPlayer` | the player who used the pick key                 |
| `Pos`         | `BlockPos` | the block that was picked                        |
| `IncludeData` | `bool`     | whether the client also asked for block entity data |

Fires after the kernel handled the packet, so the hotbar slot has already been switched — or, in creative with no matching stack, a new stack has been handed out. Air and blocks without a same-named item are still reported; the kernel simply returns early, and the event describes the request.

**`PlayerPickItemFromEntityArgs`**

| Property      | Type       | Notes                                    |
| ------------- | ---------- | ---------------------------------------- |
| `Player`      | `NcPlayer` | the player who used the pick key         |
| `EntityId`    | `int`      | network id of the entity that was picked |
| `IncludeData` | `bool`     | whether the client also asked for entity data |

The kernel handler is empty today (no entity-to-item mapping yet), so this event is the only observable trace of the request.

**`ClientJoinArgs`**

| Property             | Type     | Notes                                          |
| -------------------- | -------- | ---------------------------------------------- |
| `EntityId`           | `int`    | network id the server assigned to the local player |
| `Dimension`          | `string` | dimension key such as `minecraft:overworld`    |
| `GameType`           | `string` | game mode name of the joined world             |
| `Hardcore`           | `bool`   | whether the world is hardcore                  |
| `MaxPlayers`         | `int`    | player limit advertised by the server          |
| `ChunkRadius`        | `int`    | view distance granted to this client           |
| `SimulationDistance` | `int`    | simulation distance granted to this client     |
| `IsFlat`             | `bool`   | whether the world uses a flat generator        |
| `Seed`               | `long`   | world seed sent to the client                  |

Fires after the login packet has been applied and the client has switched to the world screen, so client state read inside the callback is complete.

**`ClientDisconnectArgs`**

| Property | Type     | Notes                                                     |
| -------- | -------- | --------------------------------------------------------- |
| `Phase`  | `string` | connection phase at disconnect: `login`, `configuration` or `play` |
| `Reason` | `string` | disconnect reason; literal text or a translation key      |

A rejected login comes through this event too, with `Phase` set to `login`. `Reason` is not resolved against the language files: a translatable reason arrives as its key, a kick for example is `multiplayer.disconnect.kicked`, so a mod that shows the reason should translate it or fall back to the key.

**`ClientEntityAddedArgs`**

| Property    | Type     | Notes                                              |
| ----------- | -------- | -------------------------------------------------- |
| `EntityId`  | `int`    | network id assigned by the server                  |
| `TypeId`    | `string` | registry id of the entity type                     |
| `X`         | `double` | spawn position X                                   |
| `Y`         | `double` | spawn position Y                                   |
| `Z`         | `double` | spawn position Z                                   |
| `YRot`      | `float`  | spawn yaw in degrees                               |
| `XRot`      | `float`  | spawn pitch in degrees                             |
| `OnGround`  | `bool`   | whether the server reported it as on the ground    |

Fires after the client level stored the server-sent entity, so the client-side copy is already present when the callback runs. The probe replays `ClientLevel.AddEntity` through `NcAccess`, keeping the client assembly off the server path. Entity movement and removal are not events yet.

**`PacketReceivedArgs`**

| Property        | Type     | Notes                    |
| --------------- | -------- | ------------------------ |
| `Listener`      | `object` | the listener receiving this packet |
| `Packet`        | `object` | the packet object itself  |
| `IsServerbound` | `bool`   | whether it is a serverbound packet |

Fires for every inbound packet, covering all four phases: handshake, status, configuration, and play. Movement packets arrive several times per tick, so do not do time-consuming work in the callback. The packet is already decoded into an object but has not entered the business layer; to distinguish types, inspect `Packet` yourself. Outbound packets are outside this event's scope.

***

## 3. Extension points

### 3.1 Command registration

The timing is `ServerEvents.CommandRegister`. Do not cache this event's args; the internal command tree is built only once at startup.

```csharp
public void Register(
    string name,                                          //command literal, without the slash
    string description,                                   //one-line description, shown in the /ncmapi ledger
    Action<LiteralArgumentBuilder<CommandSourceStack>> build);   //attach arguments and the executor
```

The `build` you receive is the kernel's brigadier builder; write arguments, subcommands, and permission predicates the kernel's way:

```csharp
ServerEvents.CommandRegister.Subscribe(args =>
    args.Register("tpall", "teleport all players to the executor", builder =>
        builder
            .Requires(s => s.HasPermission(2))            //permission predicate
            .Executes(context => { /* ... */ return 1; })));
```

With arguments:

```csharp
args.Register("heal", "heal the target players", builder =>
    builder.Requires(s => s.HasPermission(2))
        .Then(RequiredArgumentBuilder<CommandSourceStack, EntitySelector>
            .Argument("targets", EntityArgument.Players())
            .Executes(context =>
            {
                foreach (var player in EntityArgument.GetPlayers(context, "targets"))
                    player.Heal(20f);                     //illustrative
                return 1;
            })));
```

Key points:

- Calling `args.Dispatcher.Register(...)` directly also installs a command, but it does not enter the ledger and `/ncmapi` will not show it. Use `args.Register` if you want it listed.

- Commands have no permission restriction by default; add `.Requires(...)` yourself if needed.

- The behavior at execution time is entirely up to you; ModApi does not intercept it.

### 3.2 Viewing registered commands

There is a built-in `/ncmapi`, requiring permission level 2:

```
/ncmapi
Commands registered via NacreCraft-ModApi: 2 total
/ncmapi  list commands registered via NacreCraft-ModApi
  /ncmapi
/tpall  teleport all players to the executor
  /tpall
/heal  heal the target players
  /heal <targets>
```

Usage lines are computed on the fly from the command tree's node structure: literals are written by name, arguments are wrapped in angle brackets, and intermediate nodes that are themselves executable get their own line too.

***

## 4. Facades and extension points

The facades in this chapter all live under `NacreCraft.ModApi.Wrapper`; after `using NacreCraft.ModApi.Wrapper;` they are available.

Facades are `Nc*` static classes that gather capabilities scattered across the kernel into a few entry points. The kernel instance is captured by a probe when the main loop starts; when `NcServer.IsAvailable` is false everything below throws — use them only inside event callbacks, not from `Init`.

| Facade | Purpose |
| --- | --- |
| `NcServer` | server instance, tick rate, game rules, settings view, world spawn, weather, broadcast, command execution |
| `NcPlayers` | online player queries and operations (kick, teleport, health, game mode, permissions) |
| `NcWorld` | overworld block read/write and breaking, weather, time, world border, sounds, level events; takes `NcLevel` handles to reach other dimensions, coordinates are plain `x y z` ints |
| `NcRegistries` | built-in registries looked up by name (blocks, items, fluids, effects, biomes, particles, entities, block entities) |
| `NcRecipes` | recipe queries (grid crafting, stonecutting, cooking; fetch recipes by id) |
| `NcLists` | list handles (whitelist, ops, bans, IP bans) and the settings view |
| `NcStartup` | startup arguments (kernel-unrecognized tokens and name-based subscription) |
| `NcAccess` | escape hatch for kernel members the facades do not reach, see [4.3](#43-private-member-access) |
| `NcStorage` | per-world saved-data table wrapper, see [4.8](#48-storage) |

`NcPlayer` is not a static facade but an **object handle**: `NcPlayers.All` / `Find` return it, and `Player` / `Attacker` in player events are also it. Handles are read-only and constructed by probes; mods cannot get the kernel's `ServerPlayer` — the first anchor of the wrapper purity policy. The same kernel player always maps to the same handle, cached internally by weak reference and automatically invalidated once the player logs off.

`NcLevel` follows the same shape for levels. `NcWorld.Overworld` / `Nether` / `End` and `NcWorld.Get("minecraft:the_nether")` return it, and `LevelTickArgs.Level` is one too. It carries the dimension id, time, weather, build height, tick count, and chunk force-loading; block operations stay on `NcWorld` and take the handle plus `x y z`. `BlockPos` never shows up, so a mod's dll carries no reference to the kernel level type.

`NcEntity` is the generic entity handle: `EntityDeathArgs.Entity` is one, and one kernel entity always maps to the same handle through a weak-reference cache. It carries `EntityId`, `Uuid`, `TypeId`, `X` / `Y` / `Z`, `IsPlayer`, and `Player` (the `NcPlayer` handle when the entity is a player).

The remaining capabilities are also wrapped as handles:

| Handle | Wraps | Surface |
| --- | --- | --- |
| `NcServerSettings` | server.properties | typed read-only properties (port, motd, difficulty, …), the four setters (`gamemode`, `difficulty`, `player-idle-timeout`, `white-list`), `Save()` |
| `NcTickRate` | tick rate manager | `Rate` / `SetRate`, `IsFrozen` / `SetFrozen`, `Sprint` / `StopSprint`, `Step` / `StopStep` |
| `NcGameRules` | game rules table | `GetBool` / `SetBool`, `GetInt` / `SetInt` by name (int writes are clamped to the rule's declared range), `All` name list |
| `NcWorldBorder` | world border | size, center, bounds, damage, safe zone, warnings — all readable and writable |
| `NcWhiteList` / `NcOpList` | whitelist / ops | `Count`, `Names`, `Contains`, `Add`, `Remove` (ops take a permission level and expose it) |
| `NcBanList` / `NcIpBanList` | player / IP bans | `IsBanned`, `Ban(profile, reason?)`, `Unban` (IP bans are addressed by IP string) |

Which kernel types may appear unwrapped on the public surface is governed by the wrapper purity policy — see [the ModApi README](https://github.com/NacreCraftDev/NacreCraft.ModApi#wrapper-purity-policy) (whitelisted / wrapped / internal). In short: brigadier, the `Primitives` value types, `ItemStack` and `GameProfile` are frozen by contract; everything else reaches mods through an `Nc*` handle. `NcAccess` ([4.3](#43-private-member-access)) is the deliberate hole in that wall.

### 4.1 Registries

`NcRegistries` provides both whole tables and lookups by name. Whole tables are for iteration and tag-based lookup; lookups by name are for getting a single element:

```csharp
var stone = NcRegistries.FindState("minecraft:stone");     //block default state
var diamond = NcRegistries.FindItem("minecraft:diamond");
var over = NcRegistries.FindBiome("minecraft:plains");

//iterate the whole table
foreach (var id in NcRegistries.Blocks.KeySet)
    Log.Info(id.ToString());
```

Registries are assembled gradually during startup, and mods load before assembly completes, so do not cache anything looked up in `Init` — assembly is still ongoing, and a cached value will be a null reference or a stale value. Currently `BuiltInRegistries.BootStrap` is still an empty implementation; each registry is populated separately by its own Bootstrap, and the data-driven ones (biomes, recipes, etc.) have very few entries before data pack loading is wired up.

### 4.2 Recipes

`NcRecipes` is backed by a recipe table loaded from data packs; `/reload` replaces the whole table, so do not hold a `RecipeHolder` across reloads.

```csharp
if (NcRecipes.IsAvailable)
{
    var result = NcRecipes.Craft(input);                    //compute the output for a crafting grid
    var recipes = NcRecipes.StonecuttingFor(stack);         //stonecutting recipes available for this input
    var smelting = NcRecipes.CookingFor("smelting", stack); //look up by cooking type
    var byId = NcRecipes.Find("minecraft:oak_planks");      //fetch a recipe by id
}
```

### 4.3 Private member access

`NcAccess` is the escape hatch for kernel members the facades do not reach. It resolves a member by name, compiles a delegate for it on first use and caches the handle, so repeated calls cost no reflection binding.

```csharp
using NacreCraft.ModApi.Wrapper;

//a handle goes in, the kernel object comes out
var raw = NcAccess.Unwrap(player);                     //NcPlayer → ServerPlayer

//resolve a member once, then use it as often as you like
var type = NcAccess.FindType("NacreCraft.Game.Server.PlayerList")!;
var field = NcAccess.Field(type, "players");
var online = field!.Get(raw);

var method = NcAccess.Method(type, "RespawnPlayer");
method!.Invoke(raw, victim, killer);
```

| Entry | Returns |
| --- | --- |
| `Unwrap(object)` | the kernel object behind an `Nc*` handle; anything that is not a handle comes back unchanged |
| `FindType(string)` | a `Type` by full name searched across the loaded assemblies, `null` when absent |
| `Field(Type or string, name)` | an `NcField`, `null` when absent |
| `Property(Type or string, name)` | an `NcProperty`, `null` when absent |
| `Method(Type or string, name, params Type[])` | an `NcMethod`, `null` when absent; with no parameter types the first same-named overload is taken |

The three handle types expose `Name`, the declared type, and `Get` / `Set` (`Invoke` for methods), with generic overloads that cast for you. A member that cannot be written (`readonly` fields, get-only properties) reports `CanWrite` / `CanRead` as false and throws when written anyway. Static members take a `null` target.

Boundaries:

- **Member names are kernel implementation details.** A rename on the kernel side breaks a mod that reaches for it, and the purity policy's promise — a compat shim instead of a break — does not extend here. Use a facade whenever one covers what you need.
- **Overloads match exactly.** Parameter types, when given, must match exactly; without them the first same-named method wins, which is only safe when the name is not overloaded.
- **`ref` / `out` parameters and generic method definitions** cannot be compiled into a delegate and are rejected when called, and so is an argument count that does not match.
- **Private members of a base class** are not reachable through the derived type; resolve them on the type that declares them.

### 4.4 Capability lookups

Capability lookups are the extension half of ModApi, modelled on Fabric's `*ApiLookup`: a mod publishes a service for some blocks, items or entity types, and another mod queries it without knowing who provided it. They live under `NacreCraft.ModApi.Capability`.

| Lookup | Register | Find |
| --- | --- | --- |
| `NcBlockApiLookup<TApi, TContext>` | `RegisterForBlocks(provider, params Block[])`, `RegisterForBlockEntities(provider, params BlockEntityType[])`, `RegisterFallback(provider)` | `Find(BlockState, BlockEntity?, context)`, `Find(NcLevel, BlockPos, context)` |
| `NcItemApiLookup<TApi, TContext>` | `RegisterForItems(provider, params Item[])`, `RegisterFallback(provider)` | `Find(ItemStack, context)` |
| `NcEntityApiLookup<TApi, TContext>` | `RegisterForTypes(provider, params EntityType[])`, `RegisterFallback(provider)` | `Find(Entity, context)` |

```csharp
using NacreCraft.ModApi.Capability;

public interface IEnergyStorage { int Energy { get; } }

//provider side, from Init
var lookup = NcBlockApiLookup<IEnergyStorage, object?>.Get("mymod:energy");
lookup.RegisterForBlocks(
    (state, entity, _) => entity is null ? null : new BatteryStorage(entity),
    MyBlocks.Battery);

//consumer side, from a tick or event callback
var storage = NcBlockApiLookup<IEnergyStorage, object?>.Get("mymod:energy")
    .Find(NcWorld.Overworld, new BlockPos(x, y, z), null);
```

Rules worth knowing before choosing this over a plain event:

- `Get(id)` returns the same instance for the same `(TApi, TContext)` pair; another mod reaches the same table by using the same id and the same two types. Different types under one id are separate tables, so publish the service interface and context type together.
- Registration is an init-time action. Registering the same block, block entity type, item or entity type twice throws `InvalidOperationException` — a silent last-wins would hide two mods fighting over one block. `RegisterFallback` replaces the previous fallback instead.
- Lookup order is block entity provider → block provider → fallback; item provider → fallback; entity type provider → fallback.
- A provider returning `null` means "this one does not expose the service", not an error. `Find` on an unloaded chunk, on a non-block state, or on an empty item stack returns `null` without calling any provider.
- The tables are concurrent, but the provider itself runs on the caller's thread; a provider that reads mutable world state must cope with being called from wherever the query came.
- Queries do not touch kernel code, so a lookup works on both client and server, in `Init` and in callbacks alike — unlike the chapter 4 facades, which throw outside the server main loop.

### 4.5 Mod packs

A mod can contribute a data pack and, on the client, a resource pack, so its recipes, tags, loot tables, functions and assets load with the game. Registration happens in `Init`; staging happens later, right before the kernel's pack repository scans, so the file layout is decided only after every mod had its say.

```csharp
using NacreCraft.ModApi.Pack;

//resources embedded in this mod: data/... and assets/... are taken as pack content
NcModPacks.Register("mymod");

//a folder or a zip works the same way; priority decides who wins a resource conflict
NcModPacks.RegisterFolder("mymod.config", "config-packs/mymod", NcPackSide.ServerData, priority: 10);
NcModPacks.RegisterZip("mymod.zip", "packs/mymod.zip", NcPackSide.ServerData);
```

| Entry | Notes |
| --- | --- |
| `Register(id, side, priority, enabledByDefault)` | uses the calling mod assembly; takes embedded resources named `data/...`, `assets/...`, `pack.mcmeta` and `pack.png` |
| `RegisterFolder(id, path, ...)` | copies a directory; the directory itself is not part of the pack |
| `RegisterZip(id, path, ...)` | extracts the archive; one wrapping directory is flattened when the pack has no `pack.mcmeta` at its root |
| `Registered` | every registration so far, in registration order |

Staging result: a folder named `ncmod-<id>` under `datapacks/` on the server and under `resourcepacks/` on the client. `pack.mcmeta` is generated when the pack does not ship one, using the running pack format, so a pack cannot be rejected as incompatible. The folder carries a `.ncmod-pack.json` marker naming its id and a fingerprint of the source; an unchanged source is not copied again, and a folder whose mod is gone is deleted on the next start.

Settings live in `config/nacrecraft-modapi/mod_packs.json`:

```json
{
  "packs": {
    "mymod": { "enabled": true, "priority": 0 }
  }
}
```

- `enabled` false keeps the pack out of the repository entirely, and removes its staged folder.
- `priority` orders the mod packs against each other; a higher value wins a resource conflict. Mod packs always sit above vanilla and below user packs, matching Fabric's ordering, so a server owner can still override a mod with a hand-made pack.
- The file is written with an entry per registered pack on first run; unknown ids stay untouched.

Take effect on restart. `/reload` and `/datapack` are still kernel stubs (`resource reload is not implemented`, `datapack pack repository is not wired to the server yet`), so changing the config or the pack content needs a server restart until the kernel wires a re-scan.

### 4.6 Content registration

`NcContent.Register` fires once per process, after vanilla blocks and items are registered and before the registries freeze. Subscribe in `Init`; the callback runs on both the server and the client.

```csharp
using NacreCraft.ModApi.Content;
using NacreCraft.Registry;

NcContent.Register.Subscribe(args =>
{
    var block = args.RegisterBlock(Identifier.Parse("mymod:ruby_block"),
        NcBlockSettings.Create().Strength(3f, 6f).LightLevel(7));

    //The block item shares the block id in the separate item registry and places the block
    args.RegisterBlockItem(Identifier.Parse("mymod:ruby_block"), block);

    args.RegisterItem(Identifier.Parse("mymod:ruby"), new RubyItem());
});

public sealed class RubyItem : Item
{
    public override Identifier Id => Identifier.Parse("mymod:ruby");
}
```

- `RegisterBlock(id, settings)` creates a block whose behavior comes from the settings: `Strength`, `LightLevel`, `RandomTicks`, `NoOcclusion`, `NoCollision`, state properties via `Property`, default values via `DefaultState`.
- `RegisterBlock(id, block)` registers a `BlockBehaviour` subclass when behavior callbacks need overrides.
- `RegisterBlockItem(id, block)` creates and registers a `BlockItem` for the block; the item keeps the mod's namespace and places the block through the kernel's placement path.
- `RegisterBlockEntityType(id, type)` registers a `BlockEntityType` subclass into `BLOCK_ENTITY_TYPE` and the kernel's raw-id and key reverse maps. The type's `Id` must equal the key, and `RawId` must be unique; a block enables it by overriding `CreateBlockEntity` to return a matching `BlockEntity`.
- `RegisterEntityType(id, type)` registers an `EntityType<object>` subclass into `ENTITY_TYPE` and its raw-id map. The type supplies its `Factory`; custom `Entity`/`Mob` subclasses are created through the type.
- `RegisterEntityAttributes(type, attributes)` installs a `DefaultAttributes` table for an entity type, used when `Mob` constructs its attribute map.
- Content base classes are the deliberate exception to the wrapper purity policy: `BlockBehaviour`, `Item`, `BlockItem`, `BlockEntity`, `BlockEntityType`, `Entity` and `EntityType` are meant to be subclassed, exactly like Fabric's counterparts. A kernel rename breaks the mod, the same way it does in Fabric.
- The registration window is open only inside the callback (`IsOpen` is false outside it); a duplicate id throws, and the block's or item's `Id` must equal the registration key.

Custom block entity and entity types use the same window:

```csharp
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Nbt;
using NacreCraft.Registry;
using NacreCraft.Registry.EntityAttribute;

NcContent.Register.Subscribe(args =>
{
    args.RegisterBlockEntityType(Identifier.Parse("mymod:ruby_entity"), new RubyBlockEntityType());
    var golem = args.RegisterEntityType(Identifier.Parse("mymod:ruby_golem"), new RubyGolemType());
    args.RegisterEntityAttributes(golem,
        AttributeSupplier.Builder.Create()
            .Add(EntityAttributes.MaxHealth, 40.0)
            .Add(EntityAttributes.MovementSpeed, 0.25)
            .Build());
});

public sealed class RubyBlockEntityType : BlockEntityType
{
    public override Identifier Id => Identifier.Parse("mymod:ruby_entity");
    public override int RawId => 200;
    public override BlockEntity Create(BlockPos pos) => new RubyBlockEntity(this, pos);
}

public sealed class RubyBlockEntity(BlockEntityType type, BlockPos pos) : BlockEntity(type, pos)
{
}

public sealed class RubyGolemType : EntityType<object>
{
    public override Identifier Id => Identifier.Parse("mymod:ruby_golem");
    public override int RawId => 201;
    //Mob subclasses take the type in their constructor; Factory is assigned by the mod
}
```

- The kernel has no public registration entry for these types yet, so ModApi performs the registration through reflection into the same private kernel hooks the loader uses (`BlockEntityTypes.Register`, `EntityTypes.Register`, and the `ByRawId` collision maps). This is the .NET counterpart of Fabric API's accessor mixins for `BlockEntityType` and `DefaultAttributes`.
- `RawId` is the numeric network index sent in entity and block-entity sync packets; both sides must assign the same value, and two types must not share one. Unlike Fabric's registry-sync layer there is no handshake that reconciles differing raw ids, so keep them stable in mod code.

### 4.7 Network channels

`NcNetworking.Register` creates a channel keyed by a `namespace:path` id. Register it in `Init` on both sides; the same id must be registered on each side, and a duplicate registration throws.

```csharp
using NacreCraft.ModApi.Network;

var channel = NcNetworking.Register("mymod:main");

channel.Received.Subscribe(args =>
    Log.Info($"{args.Payload.Length} bytes serverbound={args.IsServerbound}"));

// Server side
channel.SendToPlayer(player, payload);
channel.SendToAll(payload);

// Client side
channel.SendToServer(payload);
```

| Member | Notes |
| --- | --- |
| `NcNetworking.Register(id)` | creates the channel; call once per id |
| `NcNetworking.Find(id)` | returns a registered channel, `null` when absent |
| `NcChannel.Id` | the identifier carried by every packet |
| `NcChannel.Received` | `NcEvent<NcChannelMessageArgs>`; `Player` is the sender on the server and `null` on the client |
| `NcChannel.SendToPlayer` / `SendToAll` | server side only |
| `NcChannel.SendToServer` | client side only; throws when there is no active connection |

Boundaries of v1:

- Payloads are raw `byte[]`; the mod owns their format. A payload larger than the kernel limit is rejected before it reaches the connection.
- The server probe covers the play phase. Configuration-phase custom payloads are ignored on the server, while the client probe covers both play and configuration.
- The client handler has no behavior to preserve, so the client probe publishes without replaying it; the server probe replays the play handler first.
- A packet on a channel the receiving side never registered is logged and dropped.

#### Typed channels

The wire format stays raw bytes; a typed channel pairs a raw channel with an `INcPayloadCodec<T>` so senders and receivers pass values instead:

```csharp
using NacreCraft.ModApi.Network;

var channel = NcNetworking.Register("mymod:state", NcCodecs.Json<MyState>());
channel.Received.Subscribe(args => Use(args.Value, args.Player));

channel.SendToPlayer(player, state);
channel.SendToAll(state);
channel.SendToServer(state);
```

| Entry | Notes |
| --- | --- |
| `NcNetworking.Register<T>(id, codec)` | registers a raw channel and wraps it as `NcTypedChannel<T>` |
| `NcTypedChannel<T>.Received` | `NcEvent<NcTypedChannelMessageArgs<T>>`; `Value` is the decoded value. A payload the codec rejects is logged and dropped without throwing out of the probe |
| `NcTypedChannel<T>.SendToPlayer` / `SendToAll` / `SendToServer` | encode `Value` and call the matching raw channel send |
| `NcTypedChannel<T>.Raw` | the underlying `NcChannel` |
| `INcPayloadCodec<T>` | `Encode` / `Decode`; `NcPayloadCodec<T>` and `NcCodecs.Create` build one from delegates, while `NcCodecs.Utf8` and `NcCodecs.Json<T>()` are ready-made |

### 4.8 Storage

`NcStorage` wraps the kernel's per-world `SavedDataStorage`. The table is resolved from the running server and also captured by the save probe before `SavedDataSaving` publishes; outside a server `IsAvailable` is false and every call throws. A mod defines a `SavedData` subclass and a `SavedDataType<T>` descriptor (the same extension pattern as `BlockBehaviour` / `Item`), then reaches the table through the facade:

```csharp
using NacreCraft.ModApi.Wrapper;
using NacreCraft.Nbt;
using NacreCraft.Registry;
using NacreCraft.Storage;

public sealed class MyData : SavedData
{
    public int Counter { get; set; }
    public override string Id => "mymod:data";

    public override CompoundTag Save(CompoundTag tag)
    {
        tag.PutInt("counter", Counter);
        return tag;
    }
}

public sealed class MyDataType : SavedDataType<MyData>
{
    public string Id => "mymod:data";

    public MyData Create(CompoundTag tag, RegistryAccess registryAccess)
        => new MyData { Counter = tag.GetIntValue("counter") };
}

var data = NcStorage.ComputeIfAbsent(new MyDataType());
data.Counter++;
NcStorage.Set(new MyDataType(), data);
await NcStorage.ScheduleSave();
```

| Member | Notes |
| --- | --- |
| `IsAvailable` | true once the running server or the save probe has supplied the table |
| `ComputeIfAbsent<T>(type)` | loads or creates the entry, caching it by `type.Id` |
| `Get<T>` / `GetOrLoad<T>` / `Set<T>` | cached lookup, disk load, and cache-plus-dirty replacement |
| `ScheduleSave()` | writes every dirty entry now |

Files live under the world's `data/` directory: `namespace:path` becomes `namespace/path.dat`. The table is released when the server stops; a new server run captures its own.

***

## 5. Internals

You do not need this section to write mods, but it may help when debugging.

### 5.1 Probes

| Class                                                    | Form        | Responsibility                                              |
| -------------------------------------------------------- | ----------- | ----------------------------------------------------------- |
| `Internal.SignalProbe.OnSignal(string)`                  | Mark ×6     | all "something happened" signals funnel into one method, dispatched to the matching event by `label` |
| `Internal.CommandProbe.OnCommandsReady(object)`          | CallSite    | replaces the call to `EffectCommand::Register`; after restoring the original call it fires `CommandRegister` |
| `Internal.CommandProbe.OnExecute` / `OnSendSuccess` / `OnSendFailure` | CallSite ×3 | command execution and feedback; each replays the kernel call and publishes `CommandExecuted` or `CommandResponse` |
| `Internal.PlayerProbe.OnXxx(object, ...)`                | CallSite ×6 | player events, one method per hook point; after restoring the original call it publishes the event |
| `Internal.LevelProbe.OnChunkXxxAssigned(object, object)` | CallSite ×3 | chunk events, hooked at the assignment sites of `ServerChunkCache`'s three callback properties; a wrapper delegate is layered on before handing control back to the kernel |
| `Internal.BlockProbe.OnXxx(...)`                         | CallSite ×3 | block events; breaking and drops hook `ServerBlockUpdates`, state changes hook the interface method on `IBlockUpdateSink`; the break probe reads back the cancellation verdict |
| `Internal.InteractionProbe.OnXxx(object, object)`        | CallSite ×5 | interaction events; each probe replays the original packet handler first, then publishes |
| `Internal.ClientProbe.OnXxx(object, object)`             | CallSite ×3 | client connection events; the login probe replays the original handler, the two disconnect probes cover the login phase and the configuration/play phases |
| `Internal.ClientProbe.OnAddEntity(object, int, object, Vec3, float, float, Vec3, bool)` | CallSite | client entity spawn; replays `ClientLevel.AddEntity` through `NcAccess` and publishes `EntityAdded` |
| `Internal.PackProbe.OnXxx(...)`                          | CallSite ×4 | mod packs; the discovery probes stage the packs before the source scans, the selection probes filter disabled packs and order the rest |
| `Internal.NetworkProbe.OnScheduleIfPossible` / `OnHandleNow` | CallSite ×2 | inbound packets; one event covers every phase |
| `Internal.NetworkChannelProbe.OnServerCustomPayload` / `OnClientCustomPayload` | CallSite ×2 | custom payload channels; the server probe replays the play handler, the client probe publishes directly |
| `Internal.EntityProbe.OnTriggerDeath(object)`            | CallSite    | entity death; replays the private `TriggerDeath` through reflection and publishes after it returns |

`SignalProbe`'s signature takes only `string`, and the reference-typed parameters of the other probes are declared as `object`. That is a widening choice: the replacement is called with whatever the original call site pushes, and `object` accepts all of it while staying valid if a kernel signature later widens to a base type. Kernel types appear only inside method bodies, where a cast is safe.

Injection timing is a separate matter. Rules built by `pit` register the replacement assembly by path, and `NacreCraft.Hook` resolves the replacement method from that file's metadata (`RegisterReplacementPath`), so a kernel type inside a probe signature never loads that type's assembly and never closes its rewrite window.

The only things that cannot be `object` in a signature are value-type parameters and return values: `object` is a reference on the stack while `float`/`bool` are values, and a mismatch is invalid IL. So `PlayerProbe.OnHurtPlayer` keeps `float` for the damage amount, and `OnRemovePlayer` and `OnHurtPlayer` keep `bool` return values.

`BlockProbe` is the one place where kernel value types have to appear: `BlockPos` and `BlockState` are passed by value and `object` would not match the stack shape. They come from `NacreCraft.Primitives` and `NacreCraft.Registry`. This stays safe even after a rule starts targeting `NacreCraft.Registry`, because the replacement method is imported from metadata and the assembly itself is never loaded while rules are being applied — verified with a `Mark` rule on `NacreCraft.Registry.Entity::Save` while `BlockProbe` was already in the process: the log still shows the Registry rewrite.

The order that keeps this true is in the loader, not in the probe: replacement assemblies are loaded first (`PreloadReplacers`), kernel targets are rewritten afterwards (`PreloadTargets`), and nothing in between may reflect over mod types. Resolving a replacement through reflection instead of the registered path would load the assemblies named in its signature, and that is the failure mode to avoid if the hook engine is ever reworked.

### 5.2 Hook point list

ModApi's `ncmod.json` contains forty-three rules; the event rows in 2.1 map one-to-one, the pack rows in 4.5 add four more, the content registration row in 4.6 adds one, and the network channel rows in 4.7 add two. To change a hook point or add a rule, edit this file; after editing, rebuild (it is an embedded resource) and put the resulting dll back into `mods/` — the latter is already done automatically by `pit build`'s deploy step, and missing it manifests as the rules not taking effect at all.

The four lifecycle phases come from three hook shapes: `Starting` is a Mark on `DedicatedServer::InitServer` (the first statement of boot), `Started` and `Stopping` are Marks on `MinecraftServer::Run` and `DedicatedServer::Stop` entries, and `Stopped` needs no rule of its own — `ServerProbe.OnServerRun` wraps the single call to `Run`, publishes `Stopped` when it returns, and only then lets the captured server instance go.

`CommandManager::Execute` has two overloads that share one rule. `NacreCraft.Hook`'s CallSite matches call sites by "type + method name", not by parameter list, and both overloads take two parameters, so the probe can take `object` for the first parameter and dispatch by the real type.

The two `PacketProcessor` rules are complementary: play-phase packets go through `ScheduleIfPossible` into the main-thread queue, while handshake and status phases go through `HandleNow` for immediate handling; any given packet passes through only one of them. Hooking only the former misses the handshake and status phases — which happen to be the easiest to probe with scripts, so during debugging this is easily misread as "the rule did not take effect".

The three chunk rules hook the **assignment sites** of `ServerChunkCache`'s three callback properties, not the read sites. The reason is that those three properties are unicast and already occupied by the kernel itself when `PersistentServerLevel` is constructed (they inject save and block-entity cleanup logic); a mod assigning directly would override the kernel's copy — unloads not persisted, block entities not cleaned up, and with no error at all. Hooking the assignment site lets the kernel's callback and the probe be chained at that moment; the assignment happens only once, and each subsequent trigger adds one layer of delegate forwarding.

`PlayerList::RespawnPlayer` is private, so the probe cannot restore the original call; that one goes through reflection (called once per death, so the overhead is negligible). This also leaves a door open for kernel alignment: if `InternalsVisibleTo` is added for it in the future, it can be swapped to a direct call.

### 5.3 Ledger

`Internal.NcCommandRegistry` records commands registered through `args.Register`. It is only a ledger and does not take part in command execution; the commands themselves are installed on the kernel dispatcher, so even if the ledger has problems, the commands still work.

***

## 6. To be added

The following are hook points whose locations are confirmed but that have not yet become events (the list was produced by `__scan_mod_api.py` at the repository root):

| Direction         | Candidate hook points                                                        |
| ----------------- | ---------------------------------------------------------------------------- |
| World             | level load and unload, `ServerChunkCache` chunk batching                     |
| Terrain generation | `ChunkGenerator::Generate` stages per `ChunkStatus`, `WorldGenRegion::SetBlockState` |
| Network           | per-packet-type `ServerGamePacketListenerImpl::HandleXxx` (currently only a unified entry point) |

Directions already done: level ticks became `ServerEvents.LevelTick`, saved data persistence became `ServerEvents.SavedDataSaving`, command execution became `ServerEvents.CommandExecuted`, command feedback became `ServerEvents.CommandResponse`, blocks became `ServerEvents.BlockChanged` / `BlockBroken` / `ItemDropped`, the five player packet handlers became `PlayerUseBlock` / `PlayerUseItem` / `PlayerInteractEntity` / `PlayerPickItemFromBlock` / `PlayerPickItemFromEntity`, client connection phases became `ClientEvents.Join` / `Disconnect`, client entity spawns became `ClientEvents.EntityAdded`, entity death became `ServerEvents.EntityDeath` (carrying an `NcEntity` handle), the lifecycle is now four phases (`Starting` / `Started` / `Stopping` / `Stopped`), and custom payloads became `NcNetworking` channels (section 4.7).

Two infrastructure pieces landed with the wrapper purity policy: handler exceptions are isolated inside `NcEvent.Publish` (logged, never propagated into the kernel), and cancellable events exist as a mechanism (`INcCancellable` + probe-side verdict readback), first used by `ServerEvents.PlayerBlockBreak`.

Content registration covers blocks, plain items, block items, block entity types, entity types and entity attributes (section 4.6). Block entity and entity types register through reflection into the kernel's private registration hooks and raw-id maps, since the kernel does not expose a public entry yet. Biomes and dimension/worldgen content still depend on data-pack and worldgen source hooks that the kernel has not opened.

Hooking the block cell on `SetBlock` does not work: it has two default parameters, `notifyNeighbors` and `strict`, so compiled call sites take anywhere from 4 to 6 parameters, and since CallSite matches by "type + method name" without looking at the parameter list, one replacement method cannot handle all three stack shapes. Instead it hooks two places: state sync hooks `IBlockUpdateSink::BlockChanged` (the only interface call in `ServerLevel.SetBlock`, covering every change with client sync), and breaking and drops hook `ServerBlockUpdates`' own methods.

The entity cell used to be blocked because `Entity` lives in `NacreCraft.Registry`, which was not on the injection list. That is no longer true: the loader now collects every assembly sitting in the kernel directory, excluding only the boot layer, the two loaders, the logger and the hook engine, so `NacreCraft.Registry` is a normal rewrite target. Verified with a throwaway `Mark` rule on `NacreCraft.Registry.Entity::Save`: the log shows `Rewrote and preloaded assembly NacreCraft.Registry` and the rule counting as landed.

Two bounds remain. A call site is only rewritten inside an assembly that some rule targets, so targeting a Registry type rewrites Registry but not Game — hooking the Game half needs a rule that names a Game type. And private/protected members cannot be replayed from a probe directly: `EntityProbe.OnTriggerDeath` restores the private `LivingEntity::TriggerDeath` call through reflection, the same way `PlayerList::RespawnPlayer` would.

For the network cell, `HandleChat` has long existed and `NetworkEvents.PacketReceived` provides a unified entry point, so per-`HandleXxx` hooks are much less valuable; only scenarios needing fine-grained filtering by packet type are worth adding.

Level load and unload have no convergence point on the NC side: `DedicatedServer::CreateLevel` is private, so the original call can only be restored by reflection like `PlayerList::RespawnPlayer`; the unload path is even more scattered. To do it, first settle what the event args should be.

All of the remaining ones need object references (entity instances, etc.), so they must use `CallSite` rather than `Mark`; if a kernel value type appears among the parameters, it can only be written into the replacement method's signature as itself.

The interface-surface list (`__modapi_api.txt`, produced by `__scan_mod_api.py --api`) was also reviewed: entries qualified as capability entry points were gathered into the chapter 4 facades by domain, and the rest that are not exposed fall into three categories — protocol and packet handling (`Network.Protocol.*`), rendering and models (`Client.Render.*`), and terrain generation and density functions (`LevelGen.*`). These are kernel internals; using them directly would tie mods to implementation details, so a stable interface should first be opened in the kernel.

On the server side there are two more things not wrapped as facades: the `ReloadableServerResources` instance hangs off `DedicatedServer`, and since ModApi does not reference `NacreCraft.Server`, wrapping it requires first opening a property on the kernel base class; `ChunkSender` and `ServerWorldBorderListener` are internal flows with no use case for mods.
