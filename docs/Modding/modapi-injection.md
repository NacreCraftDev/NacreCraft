# ModAPI — Injection and lifecycle

## Injection attributes

The preferred attributes live in `NacreCraft.ModLoader.Api.Extension`; the old `NacreCraft.ModApi.Extension` spellings are still recognized during the migration. An annotation is equivalent to a `hooks` or `mixins` entry, and an annotation wins when both describe the same injection point.

```csharp
using NacreCraft.Game.Server;
using NacreCraft.ModLoader.Api.Extension;

public static class Hooks
{
    [Inject(typeof(PlayerList), nameof(PlayerList.PlaceNewPlayer), Environment = "server")]
    public static object OnPlaceNewPlayer(object self, object connection, object profile)
        => ((PlayerList)self).PlaceNewPlayer((Connection)connection, (GameProfile)profile);
}
```

`InjectAttribute` takes the target type and method name, and exposes `HookType` (default `CallSite`), `PatchMode` (default `ILRewrite`), `Label`, `Ordinal`, `ArgumentIndex`, `SliceFrom`, `SliceTo`, `InType`, `InMethod`, `Placement` (default `Replace`), `LocalIndex`, `ConstantValue`, `Locals` and `Environment` (default `both`).

`MixinAttribute` takes the target type and exposes `Interfaces`:

```csharp
[Mixin(typeof(Level), Interfaces = new[] { typeof(ILevelExtension) })]
public sealed class LevelExtension
{
    public int ExtensionValue { get; set; }
}
```

The replacement must be a public static method. Reference-type host parameters are declared as `object`; value types keep their real type, because a boxed reference and a value type are different on the evaluation stack. The replacement class may use kernel types in its body and signatures, but it must not be resolved before the target assembly is rewritten; the engine resolves it from metadata on disk and loads it only when the rewritten code runs. With `Placement = "Replace"` the original logic has to be put back by the replacement. Use `Before` or `After` when the original call should stay. `pit hook` checks every rule against the references the runtime uses, and `pit add hook` writes a rule into the manifest for you.

The same attributes and manifest rules target any managed NacreCraft assembly except `NacreCraft.Boot` and `NacreCraft.Logging`. Rules aimed at `Hook`, `ModLoader`, the start/loader entries, the `NacreCraft` aggregate or `Config` are applied by stage0 before the target runs; kernel rules are applied before first load.

## Lifecycle

| Point | What is available |
| --- | --- |
| `preLaunch` | `NcLoader`, other mods' metadata and status; load-time rules are already applied, so target types are safe to name. No world or live server. |
| `main` | The same, plus event subscription and content registration; the kernel has not started |
| `client` / `server` | A live side: `NcServer`, `NcWorld`, `NcPlayers`, `NcLevel`, recipes, settings |
| Event callbacks | Whatever the side offers at that moment; `NcServer.IsAvailable` guards the uncertain cases |
| `Exit` | Recognized by `ModManager.ShutdownAsync`, but the current server and client shutdown paths do not call it; process exit is the guaranteed end. |

## Grading and the catalog

`NacreCraftTemplate.yaml` is the authoritative list of the public surface; `pit template` reads it.

```bash
pit template view              # list every entry
pit template view Wrapper.?    # filter by id, ? and * are wildcards
pit template example NacreCraft.ModApi.Wrapper.NcServer  # pull one example file into the project
pit template tui               # grade the api usage of the open project
```

The grade is green when a used type and member are declared, amber when the type is declared but the member is not, and red when the type is not declared at all. `pit build` applies the same catalog: an undeclared type is `NC0001` (error), an undeclared member is `NC0002` (warning). An api that works but is not in the catalog is treated as unknown, so the catalog is kept complete rather than aspirational.

`NcAccess` and the content base classes intentionally name kernel types; they are where the catalog's stability promise does not apply, together with the few facade members that return a kernel object.
