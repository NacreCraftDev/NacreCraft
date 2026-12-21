

# ModAPI
`NacreCraft.ModApi` is the stable face of the kernel for mods. The runtime ships it as a mod and pit stages it next to the project (`<Build DependsOnModApi="true" />` is the default), so a mod references it like any other assembly. The loader contract lives beside it in `NacreCraft.ModLoader.Api`.

The design rule is that a facade hands back a string, a number, a boolean or another `Nc*` handle wherever it can, so a kernel rename does not force a rebuild of every mod. There are a few documented exceptions: `NcServer.Current` and `Require` return the server object, the capability lookups query kernel objects, content classes derive from kernel base classes, and `NcAccess` exists precisely to reach kernel members.

## Namespaces

| Namespace | Contents |
| --- | --- |
| `NacreCraft.ModApi.Wrapper` | Events, `Nc*` facades and read-only handles |
| `NacreCraft.ModApi.Content` | `NcContent`, `ContentRegisterArgs` and `NcBlockSettings` |
| `NacreCraft.ModApi.Capability` | `NcBlockApiLookup`, `NcItemApiLookup`, `NcEntityApiLookup` and their provider delegates |
| `NacreCraft.ModApi.Network` | `NcNetworking`, `NcChannel`, `NcChannelMessageArgs` |
| `NacreCraft.ModApi.Pack` | `NcModPacks`, `NcModPack`, `NcPackSide`, `NcPackKind` |
| `NacreCraft.ModApi.Extension` | The legacy `[Inject]` and `[Mixin]` attributes, still recognized |
| `NacreCraft.ModLoader.Api` | `NcLoader`, `IModContainer`, `IModMetadata`, the four `INc*Initializer` interfaces |
| `NacreCraft.ModLoader.Api.Extension` | `[Inject]` and `[Mixin]` under their new contract names |

## Facades and handles

All facades are static entry points; the handles they return are read-only views over one kernel object. A handle is only valid while the object it wraps is alive, so do not cache `NcPlayer` across a disconnect or `NcLevel` across a world unload.

### Server and players

| Type | What it does | Members |
| --- | --- | --- |
| `NcServer` | Server state, broadcast, command execution, save, weather, spawn | `Current`, `IsAvailable`, `Require`, `Settings`, `TickRate`, `GameRules`, `Overworld`, `Nether`, `End`, `Running`, `TickCount`, `AverageTickTimeNanos`, `Tps`, `WorldSeed`, `SpawnPos`, `SetSpawnPos`, `DefaultGameType`, `SetDefaultGameType`, `WhiteListEnabled`, `SavingEnabled`, `SetWeather`, `SaveAll`, `Broadcast`, `Execute` |
| `NcPlayers` | Look up online players and act on them | `All`, `Count`, `Max`, `Find`, `Send`, `SendOverlay`, `Kick`, `SetGameMode`, `SetPermissionLevel`, `Teleport`, `TeleportTo`, `SetHealth`, `Heal`, `Hurt` |
| `NcPlayer` | Read-only view over one player | `Name`, `Uuid`, `EntityId`, `X`, `Y`, `Z`, `Yaw`, `Pitch`, `Health`, `MaxHealth`, `GameType`, `PermissionLevel`, `HasPermission`, `IsAlive`, `IsSneaking`, `IsSprinting` |
| `NcServerSettings` | `server.properties` at runtime; writes reach the file on `Save` | `Port`, `MaxPlayers`, `LevelName`, `Gamemode`, `Difficulty`, `OnlineMode`, `AllowPvp`, `AllowFlight`, `ViewDistance`, `SimulationDistance`, `Motd`, `WhiteListConfig`, `PlayerIdleTimeout`, `NcLanguage`, `SetGamemode`, `SetDifficulty`, `SetPlayerIdleTimeout`, `SetWhiteList`, `Save` |
| `NcGameRules` | Read and write game rules by name | `All`, `CanonicalName`, `GetBool`, `SetBool`, `GetInt`, `SetInt` |
| `NcTickRate` | Freeze, step and sprint the world clock | `Rate`, `SetRate`, `IsFrozen`, `SetFrozen`, `IsSprinting`, `Sprint`, `StopSprint`, `Step`, `StopStep` |
| `NcWorldBorder` | Size, center and damage knobs of one border | `Size`, `SetSize`, `CenterX`, `CenterZ`, `SetCenter`, `MinX`, `MaxX`, `MinZ`, `MaxZ`, `DamagePerBlock`, `SafeZone`, `WarningTime`, `WarningBlocks`, `AbsoluteMaxSize`, `Contains`, `DistanceTo` |
| `NcLists` | Whitelist, operators, bans and settings together | `WhiteList`, `Ops`, `Bans`, `IpBans`, `Settings`, `IsOp`, `IsBanned`, `IsWhitelisted` |
| `NcWhiteList` | `whitelist.json` | `Count`, `Names`, `Contains`, `Add`, `Remove` |
| `NcOpList` | `ops.json` | `Count`, `Names`, `Contains`, `PermissionLevel`, `Add`, `Remove` |
| `NcBanList` | `banned-players.json` | `IsBanned`, `Ban`, `Unban` |
| `NcIpBanList` | `banned-ips.json` | `IsBanned`, `Ban`, `Unban` |
| `NcStartup` | Command line tokens the kernel did not recognize | `Ready`, `Arguments`, `IsReady`, `Has`, `Value`, `Values`, `Subscribe` |

`NcServer.Current` is null before the server main loop starts, `IsAvailable` says whether it is there, and `Require` throws instead of returning null. Every other `NcServer` member calls `Require` internally, so read them from the server phase or from a server event callback.

### World

| Type | What it does | Members |
| --- | --- | --- |
| `NcWorld` | Block access on any dimension plus level handles | `Overworld`, `Nether`, `End`, `Get`, `DayTime`, `GameTime`, `RainLevel`, `ThunderLevel`, `IsRaining`, `IsThundering`, `Border`, `GetBlock`, `SetBlock`, `BreakBlock`, `LevelEvent`, `FindBlock`, `FindState` |
| `NcLevel` | One dimension's time, weather and height range | `Dimension`, `DayTime`, `GameTime`, `RainLevel`, `ThunderLevel`, `IsRaining`, `IsThundering`, `MinBuildHeight`, `MaxBuildHeight`, `Ticks`, `ForceLoadChunk`, `UnloadForceLoadedChunk` |
| `NcRegistries` | Registry lookup by namespaced id | `Blocks`, `Items`, `Fluids`, `MobEffects`, `Biomes`, `Particles`, `EntityTypes`, `BlockEntityTypes`, `FindBlock`, `FindState`, `FindItem`, `FindFluid`, `FindMobEffect`, `FindBiome`, `FindParticle`, `FindEntityType`, `FindBlockEntityType` |
| `NcRecipes` | Crafting, stonecutting and cooking recipes | `Manager`, `IsAvailable`, `Require`, `Count`, `StonecutterCount`, `CookingCount`, `Craft`, `Find`, `StonecuttingFor`, `CookingFor` |

`NcWorld.GetBlock` returns null when the chunk is not loaded. `SetBlock` and `BreakBlock` run the full update chain, so they are heavier than a raw write and belong outside a per-tick hot path.

### Escape hatch

| Type | What it does | Members |
| --- | --- | --- |
| `NcAccess` | Reach a kernel member the facades do not cover; results are cached per member | `Unwrap`, `FindType`, `Field`, `Property`, `Method` |
| `NcField` | One kernel field | `Name`, `FieldType`, `CanWrite`, `Get`, `Set` |
| `NcProperty` | One kernel property | `Name`, `PropertyType`, `CanRead`, `CanWrite`, `Get`, `Set` |
| `NcMethod` | One kernel method | `Name`, `ReturnType`, `ParameterCount`, `Invoke` |

`NcAccess` is a deliberate leak: a member rename breaks the lookup, and the object it returns is a real kernel type. Prefer a facade, and treat `NcAccess` as the last resort rather than the normal route.
