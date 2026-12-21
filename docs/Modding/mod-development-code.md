# Mod Development — Entrypoints and builds

## Entrypoints

An entrypoint is a public type in the mod's own assembly with a public parameterless constructor. It implements one of four interfaces from `NacreCraft.ModLoader.Api`, and the manifest lists its full name under the matching phase.

| Phase | Interface | Method | When it runs |
| --- | --- | --- | --- |
| `preLaunch` | `INcPreLaunchInitializer` | `OnPreLaunch()` | After every mod is assembled, before any `main` |
| `main` | `INcModInitializer` | `OnInitialize()` | After every `preLaunch`, before the kernel starts |
| `client` | `INcClientModInitializer` | `OnInitializeClient()` | On the client, when the kernel reaches its client anchor |
| `server` | `INcServerModInitializer` | `OnInitializeServer()` | On the server, when the kernel reaches its server anchor |

All four methods are synchronous and return `void`. The loader runs `preLaunch` and `main` itself; the client and server phases are driven by ModApi through `NcLoader.InvokeEntrypoints<T>`, so a mod never calls its own phase methods. Every phase runs in load order, and all `preLaunch` calls finish before the first `main` call.

The generated template uses one `ModEntry` type for three phases: it implements `INcModInitializer`, `INcClientModInitializer` and `INcServerModInitializer`, and the manifest lists it under `main`, `client` and `server`. `OnInitialize` only logs; `ModEntry.Client.cs` and `ModEntry.Server.cs` hold the side-specific subscriptions. Split the type when the sides grow far apart.

```csharp
using NacreCraft.Logging;
using NacreCraft.ModLoader.Api;
using NacreCraft.ModApi.Wrapper;

namespace Example;

public sealed class ModEntry : INcModInitializer
{
    public void OnInitialize()
    {
        Log.Info("example-mod loaded");

        ServerEvents.PlayerJoin.Subscribe(args => Log.Info($"join {args.Player.Name}"));
    }

    // Exit is recognized by ModManager.ShutdownAsync as a duck-typed hook
    // (public, no parameters, void or Task). The current server and client
    // shutdown paths do not invoke it yet.
    public void Exit() => Log.Info("example-mod stopping");
}
```

The client phase gets its own type only when the code needs a live client:

```csharp
public sealed class ClientEntry : INcClientModInitializer
{
    public void OnInitializeClient()
    {
        // The client is up here: screens, input, client-only state.
        ClientEvents.Join.Subscribe(args => Log.Info("client entered a world"));
    }
}
```

Rules that the loader enforces, and the line it reports when one is broken:

- The type must exist in the mod's own assembly; `entrypoint type {name} not found`.
- It must implement the phase interface; `entrypoint {name} does not implement {interface}`.
- It must have a public parameterless constructor; `entrypoint {name} lacks a public parameterless constructor`.
- An exception thrown from any phase marks that mod `Error` and is reported. The remaining mods continue loading.
- A mod skipped by the loader because of its environment or dependencies never has any phase called.

Phases run before the kernel exists (`preLaunch` and `main`), so kernel facades such as `NcServer`, `NcWorld` and `NcPlayers` are not available there. `main` is the right place to subscribe to events and to register content: the event tables are already live, and `NcContent.Register` fires once the kernel reaches content registration, before the registries freeze. Use `client` and `server` for code that needs a running game.

**State between phases.** Do not rely on an entrypoint field being visible from another phase. Use static state when two phases of the same mod must share something.

## Build and run

```bash
pit build                 # checks, compiles and deploys
pit build --check-only    # manifest, api, syntax and injection checks only
pit build --lint          # add the Roslynator quality rules
pit build --taint         # follow untrusted input to dangerous apis
pit runserver             # build, then start the server
pit runclient             # build, then start the client
```

`pit build` lays down the kernel references and declared packages, validates `ncmod.json`, checks api usage against the template catalog, checks C# syntax and injection rules, compiles, and runs the build targets the packages ship. The result is `Build/out/<AssemblyName>.dll`. A project with a `<Deploy>` target copies the dll into the named directories after a successful build. An unchanged project, including the same source set, is reported as up to date; the checks and compiler are skipped, while `--check-only`, `--lint` and `--taint` still force the checks.

`pit runserver` and `pit runclient` build first, stage the mod and its dependencies into the run directory, prepare the runtime and launch the side. Everything after the command is passed through unchanged, so `pit runserver --debug` starts the server with `--debug` and makes `NcLoader.IsDevelopmentEnvironment` true. The first run downloads the vanilla jar and the assets; later runs reuse the cache.

A minimal `.ncproj` for a mod looks like this:

```xml
<ncproj version="1">
  <Build AssemblyName="ExampleMod" />
  <Server Args="--nogui" />
  <Client Version="26.2" />
  <Deploy To="run/mods" />
</ncproj>
```

Every setting not written here comes from the machine `Config.ncproj`, then from the built-in `Config.ncproj`: `Configuration=Release`, `Output=Build/out`, `Optimize=true`, the kernel `Sources` and the rest. A project writes a field only when it wants a different value; writing one field does not discard the others. See [Global config](../PIT/pit-config.md).

`pit clean` removes `Build/` and keeps the downloads. `pit runclient` and `pit runserver` share the `run/` folder, so the same staged mods serve both sides.
