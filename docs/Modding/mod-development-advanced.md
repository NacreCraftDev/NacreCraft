# Mod Development — ModApi, dependencies and injection

## Using the ModApi

The ModApi is itself a mod that exposes stable facades, wrappers and events. Where it can, it keeps kernel types off the public surface, so a kernel rename does not force a rebuild as long as the ModApi keeps compiling. The full reference is on the [ModAPI page](./modapi.md); the common shape is:

```csharp
using NacreCraft.ModApi.Content;
using NacreCraft.ModApi.Network;
using NacreCraft.ModApi.Wrapper;
using NacreCraft.Registry;

public void OnInitialize()
{
    NcContent.Register.Subscribe(args =>
    {
        args.RegisterBlock(Identifier.Parse("example:ruby_block"),
            NcBlockSettings.Create().Strength(3f, 6f).LightLevel(7));
    });

    var channel = NcNetworking.Register("example:main");
    channel.Received.Subscribe(args => Log.Info($"{args.Payload.Length} bytes"));

    ServerEvents.BlockBroken.Subscribe(args =>
        Log.Info($"{args.Pos} broken by {args.Player?.Name ?? "the environment"}"));
}
```

Content registration runs on both sides and must happen before the registries freeze, which is why it belongs in `main`. Network channels are registered on both sides under the same id. Events return a handle; dispose it to unsubscribe. A callback that throws is logged and does not stop the other subscribers.

Facades that describe a live side (`NcServer`, `NcWorld`, `NcPlayers`, `NcLevel`) are usable from the `client` and `server` phases and from event callbacks, not from `main`. `NcAccess` is the escape hatch when a facade does not cover a kernel member.

## Dependencies

`depends`, `provides`, `breaks` and `conflicts` all take the same version constraint syntax:

| Constraint | Matches |
| --- | --- |
| `*` or empty | Any version |
| `1.2` | Segment prefix: `1.2` and `1.2.3`, but not `1.3` |
| `=1.2.3` | Exact after zero padding, so `=1.2` also matches `1.2.0` |
| `!=1.2.3` | The negation of `=` |
| `^1.2.3` | Same major and not below the baseline; with major `0` it compares the minor instead, so `0.1` and `0.2` are incompatible |
| `>=1.2.3`, `<=`, `>`, `<` | Comparison against the baseline |
| `a,b` | Both terms must hold (AND) |
| `a\|\|b` | Either term may hold (OR); `\|\|` splits first, then commas |

Version numbers use the leading digits of each dot-separated segment, so `26.2-nacrecraft` compares as `26.2`.

The virtual id `nc-loader` stands for the kernel itself. Its version is the kernel main assembly's `ProductVersion`, so a mod can require a kernel version without depending on a real mod.

```json
{
  "depends": {
    "nc-loader": ">=0.1",
    "example-lib": "^1.2"
  }
}
```

A library mod publishes an alias instead of making every dependent name its id:

```json
{ "id": "example-lib-core", "provides": ["example-lib"] }
```

Solver behavior, in order:

1. Mods whose `environment` does not include the current side are filtered out and never appear in the load order.
2. A missing dependency, an unmatched version, or a matching `breaks` entry skips the declaring mod with a named line.
3. A `conflicts` match is a warning only; both mods keep loading.
4. A mod that depends on a skipped mod is skipped too, until the set is stable.
5. The load order is the topological order over `depends` edges plus assembly-reference edges. A cycle skips only its members; the rest of the folder still loads.
6. A duplicate alias is ignored for the later claimant with a line; a duplicate mod id is rejected earlier, by the scanner.

Because the solver starts from assembly references as well, a mod that references another mod's assembly loads after it even without a `depends` entry. Declare `depends` anyway when the relationship is a real requirement: the assembly edge orders a pair, it does not state a version. Two mods that reference each other form a cycle, and a cycle skips its members.

## Injecting into kernel and loader code

Injection replaces a call site or a method body in an existing assembly with a method of the mod. It is the most powerful route and the most fragile one, because the rule names kernel or loader members directly. Prefer an event whenever ModApi offers one.

Ordinary rules can target every managed NacreCraft assembly except the immutable host layer `NacreCraft.Boot` and `NacreCraft.Logging`. That includes the kernel and gameplay assemblies, `Config`, the `NacreCraft` aggregate, `Hook`, `ModLoader`, and the `ServerStart` / `ClientStart` / `Loader` entry assemblies. Loader-chain, start and main rules are applied by the pre-entry stage0 pass; kernel rules are applied before the target's first load. The manifest syntax is identical in both cases.

A rule can live in the manifest:

```json
{
  "hooks": [
    {
      "target": "NacreCraft.Game.Server.PlayerList",
      "method": "PlaceNewPlayer",
      "type": "CallSite",
      "patchMode": "ILRewrite",
      "replaceType": "Example.Hooks",
      "replaceMethod": "OnPlaceNewPlayer",
      "environment": "server"
    }
  ]
}
```

or be written as an annotation, which keeps the replacement type and method from being misspelled:

```csharp
using NacreCraft.Game.Server;
using NacreCraft.ModLoader.Api.Extension;

public static class Hooks
{
    [Inject(typeof(PlayerList), nameof(PlayerList.PlaceNewPlayer))]
    public static object OnPlaceNewPlayer(object self, object connection, object profile)
    {
        var player = ((PlayerList)self).PlaceNewPlayer((Connection)connection, (GameProfile)profile);
        // Extra work after the original call.
        return player;
    }
}
```

| Field | Meaning |
| --- | --- |
| `target`, `method` | The type and method the rule attaches to; a kernel, loader, start, main or mod type |
| `type` | The injection form, such as `CallSite`, `MethodBody`, `NewObj`, `LocalRead`, `LocalWrite`, `Constant` or `CallArg` |
| `patchMode` | `ILRewrite` before the target loads (stage0 for loader/start/main), or `RuntimeInject` through ReJIT on already loaded code |
| `replaceType`, `replaceMethod` | The mod method that runs instead |
| `environment` | `both`, `client` or `server`; a server rule does not run on the client |
| `placement` | `Replace`, or `Before` / `After` to keep the original call and insert around it |
| `ordinal`, `argumentIndex`, `localIndex`, `constantValue` | Which match to act on, for forms that have several |
| `sliceFrom`, `sliceTo`, `inType`, `inMethod` | Narrow matching to a range or a host method |
| `locals` | Local slots handed to the callback |
| `priority` | Order among rules landing on the same host; higher applies first |

The replacement method has two hard constraints:

1. Its signature may use only BCL types. Reference parameters and the return value are declared as `object`; value types keep their real type because the stack layout has to match the call site.
2. The target no longer runs its own code at that call site when `placement` is `Replace`. Put the original logic back yourself, as the example does.

A rule can also be added from the command line, which writes the manifest:

```bash
pit add hook NacreCraft.Game.Server.PlayerList PlaceNewPlayer Example.Hooks OnPlaceNewPlayer --environment server
pit hook   # check every rule against the references the runtime uses
```

Annotations win when an annotation and a manifest entry describe the same injection point. The new attributes live in `NacreCraft.ModLoader.Api.Extension`; the old `NacreCraft.ModApi.Extension` names are still recognized during the migration, but new code should use the loader namespace.

A mixin moves the fields and methods of one class into a target type:

```json
{
  "mixins": [
    {
      "target": "NacreCraft.Game.World.Level.Level",
      "source": "Example.LevelExtension",
      "interfaces": ["Example.ILevelExtension"]
    }
  ]
}
```

The attribute form is `[Mixin(typeof(Level), Interfaces = new[] { typeof(ILevelExtension) })]`. After the move the source class is an empty shell; do not use it from mod code.
