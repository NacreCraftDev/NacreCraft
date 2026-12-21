# ModAPI — Networking, packs and loader

## Network channels

`NcNetworking.Register` creates a channel keyed by a `namespace:path` id. Register the same id on both sides, in `main`. Payloads are raw bytes and the mod owns their format.

```csharp
using NacreCraft.ModApi.Network;

var channel = NcNetworking.Register("example:main");

channel.Received.Subscribe(args =>
    Log.Info($"{args.Payload.Length} bytes serverbound={args.IsServerbound}"));

channel.SendToPlayer(player, payload);   // server
channel.SendToAll(payload);              // server
channel.SendToServer(payload);           // client
```

A duplicate channel id throws. A payload larger than the kernel limit is rejected before it reaches the connection. A packet on a channel the receiving side never registered is logged and dropped. `NcNetworking.Find` returns a channel by id and `RegisteredChannels` lists what this side registered.

## Mod packs

`NcModPacks.Register` contributes a data or resource pack from the resources embedded in the mod. `RegisterFolder` and `RegisterZip` do the same for a directory or an archive. The pack is staged into `datapacks/` or `resourcepacks/` as `ncmod-<id>` before the pack repository scans.

```csharp
using NacreCraft.ModApi.Pack;

NcModPacks.Register("example:recipes");
NcModPacks.RegisterFolder("example:config_pack", "config/pack", NcPackSide.ServerData);
```

Enable state and priority live in `config/nacrecraft-modapi/mod_packs.json`, so a server owner can turn a pack off without rebuilding the mod. `NcPackSide` selects `Both`, `ServerData` or `ClientResources`; `NcPackKind` reports whether the bytes came from `Embedded`, `Folder` or `Zip`.

## Loader API

`NcLoader` is the read-only loader state. It is live from the moment the bootstrap binds, which is before any entrypoint runs, so it can be used from `preLaunch` onward.

```csharp
using NacreCraft.ModLoader;
using NacreCraft.ModLoader.Api;

ModEnvironment side = NcLoader.Environment;

if (NcLoader.IsModLoaded("other-mod"))
{
    IModContainer? container = NcLoader.GetModContainer("other-mod");
    string? version = container?.Metadata.Version;
}

foreach (var id in NcLoader.GetLoadOrder())
    Log.Info(id);
```

| Member | Meaning |
| --- | --- |
| `Environment` | The side this process bootstrapped as |
| `ModsFolder` | The folder the loader scanned |
| `LoaderVersion` | The version the `nc-loader` virtual dependency answers with |
| `IsDevelopmentEnvironment` | Whether the launch carried `--debug` |
| `IsModLoaded(id)` | Whether a mod finished its loader-owned phases and reached `Running` |
| `GetAllMods()` | Every mod in load order, failed and skipped ones included |
| `GetModContainer(id)` | One mod by id, null when it is not tracked |
| `GetLoadOrder()` | The dependency order the solver produced |
| `InvokeEntrypoints<T>(phase)` | Runs the client or server bindings of every running mod; the loader owns `preLaunch` and `main` and refuses them here |

`IModContainer` exposes `Metadata` and the live `Status`. `IModMetadata` carries `Id`, `Version`, `Name`, `Description`, `Authors`, `Contributors`, `License`, `Contact`, `Environment` and `Depends`. `ModStatus` is `NotFound`, `Scanned`, `Initializing`, `Running`, `Error`, `Skipped` or `Interrupted`. The metadata types (`ModEnvironment`, `ModStatus`, `ModContact`) are frozen contract types and live in `NacreCraft.ModLoader`.

The four entrypoint interfaces are listed under [Entrypoints](./mod-development.md#entrypoints). They are synchronous and return `void`.
