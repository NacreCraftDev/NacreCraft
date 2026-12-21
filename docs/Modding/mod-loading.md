# Mod loading flow

This page follows `ModBootstrap.Run` from the `mods/` directory to a mod whose `main` method has returned. It is the loader side of the story; the rewriting mechanics are in [Injection engine](./mod-injection.md).

## Why the loader runs before the kernel

Kernel assemblies are resolved on demand through `EmbeddedAssemblyLoader`. The first time a sub-library is resolved, the loader can still replace its bytes with a rewritten copy. After the assembly is loaded, that window is gone.

`ModBootstrap.Run` therefore runs from the process entry point before `ServerMain.Run` or `ClientMain.Run`. It uses only `NacreCraft.Boot`, `NacreCraft.Logging` and `NacreCraft.Hook`; it never references a gameplay assembly while scanning, solving or assembling rules.

## Pipeline

```text
S1  static scan            ModScanner.ScanAll
S2  manifest validation    ModScanner.ValidateRoot
S3  dependency solve       ModDependencies.Solve
    embedded libraries     ModLibs.Register
    rule assembly          ModHooks.Build
    rewriter install       EmbeddedAssemblyLoader.SetRewriter
    preload                PreloadReplacers + PreloadTargets
    runtime inject         ModHooks.ApplyRuntimeInjects
S5  prepare                ModManager.PrepareMod
S6  phases                 preLaunch for all, then main for all
    handoff                NativeModSnapshot.Publish
```

### S1: static scan

`ModScanner.ScanAll` enumerates `*.dll` in the top level of the mods directory. For each file it opens a `PEReader`, checks for managed metadata, and looks for the embedded `ncmod.json` resource. A dll without that resource is not a mod and is ignored.

The scan also records:

- the assembly name and embedded resource names, used later for jar-in-jar resolution;
- the `AssemblyRef` list, used as load-order edges;
- annotated hook and mixin rules, scanned only when the mod references `NacreCraft.ModApi` or `NacreCraft.ModLoader`;
- annotations whose arguments could not be decoded, so they can be reported instead of silently disappearing.

No assembly is loaded. Duplicate mod ids are detected here; every copy is dropped, because keeping one would make the winner depend on file order.

### S2: manifest validation

`ValidateManifest` checks the raw JSON structure before the typed model. Fatal errors skip the mod; warnings are recorded and the mod continues. The rules are listed in [Manifest reference](./mod-manifest.md#validation-and-failure-levels).

### S3: dependency solve

`ModDependencies.Solve` filters by `environment`, then processes each kept mod:

1. `depends`: resolve the id through `provides` aliases and the virtual `nc-loader` id, and check the version constraint. A miss skips the declaring mod.
2. `breaks`: if a matching mod and version are present, skip the declaring mod.
3. `conflicts`: if a matching mod and version are present, record a warning but keep both.
4. Add edges for `AssemblyRef` references to other mods.

A mod skipped in the first pass causes every mod that depends on it to be skipped in the closure pass. A dependency cycle skips only its members. The output is a topologically ordered list plus the dependency graph and the two skipped lists (environment and solver).

### Embedded libraries

`ModLibs.Register` collects every `.dll` embedded in the solved mods and hooks `AssemblyLoadContext.Default.Resolving`. When an assembly cannot be resolved, the loader reads the matching resource from the mod and loads it. This is the jar-in-jar equivalent and must be registered before rules are assembled, because a replacement class may need its own dependencies while being read.

### Rule assembly

`ModHooks.Build` sorts mods by id, then builds a type-to-assembly index from kernel metadata and every mod's metadata. The kernel is scanned first so a mod cannot shadow a kernel type by declaring the same name.

For each mod:

1. Annotation hook rules are added first; manifest hook rules are added second. A rule that repeats an injection point already declared by the same mod is skipped, which makes the annotation win.
2. Each rule is filtered by its own `environment`.
3. `type`, `patchMode` and `placement` names are parsed. An unknown name is an error for that rule, not the whole mod.
4. The target type must exist in the index; otherwise the rule is reported as “in no known assembly”.
5. The rule is added to the engine, and the target assembly is recorded as an `ILRewrite` or `RuntimeInject` target.

When two mods claim the same injection point, the first in id order wins. The displaced rule is kept in the outcome list as `ConflictLost` rather than being silently dropped.

Mixins are assembled separately. A later mixin into the same target is allowed; only members whose names collide are skipped.

### Rewriter installation and preload

If any `ILRewrite` or `RuntimeInject` target exists:

1. `ModAssemblies.Rewriter` and `EmbeddedAssemblyLoader.SetRewriter` are set to `hooks.Rewrite`. From this point, kernel and mod assemblies pass through the engine when loaded.
2. `PreloadReplacers` loads every assembly that contains a replacement method. The replacement must be resolvable when the target is rewritten.
3. `PreloadTargets` reads each kernel target's bytes, rewrites them, and loads the result immediately. This avoids depending on when the target would otherwise be resolved.
4. `ApplyRuntimeInjects` handles `RuntimeInject` rules. If the native layer is attached and the target assembly is already loaded, the engine rewrites the original bytes in memory and submits each changed method through `ncn_request_rewrite`. If the layer is missing or the target is not loaded, the batch is skipped with a warning.

A target assembly that was already loaded before `PreloadTargets` cannot be rewritten; the loader logs that its injection rules are too late.

### S5: prepare

`ModManager.LoadAllModsAsync` registers every solved mod in the manager, stores the dependency graph, and then prepares each mod:

- `ModAssemblies.Load` loads the assembly, applying the rewriter if the assembly itself is an injection target.
- For every entrypoint type: it must exist, implement the phase interface, and have a public parameterless constructor.
- Main-phase types are checked for an optional duck-typed `Exit` method.

No mod code runs in this step. It is also the point where every mod can see every other mod's types, because all assemblies are loaded before any phase starts.

### S6: phases

The loader runs `preLaunch` for every mod, then `main` for every mod, in the solved order.

- One class instance is created per entrypoint binding, on first use, and host services are injected.
- A mod's phase failure marks that mod `Error`; the remaining mods continue.
- A pre-load callback can `Skip`, `Interrupt` or continue a mod. The default is continue.
- Mods that finish all their phases become `Running`.

`ModHost.Bind` happens before any phase runs, so `NcLoader` answers during `preLaunch` and `main`. `client` and `server` entrypoints are invoked later by ModApi through `NcLoader.InvokeEntrypoints`.

### Handoff

The loader hands the mod list to the native layer (`NativeModSnapshot.Publish`) so a hardware-fault report can name the loaded mods. It also returns the accumulated problems to the entry point, which shows the failure window once the language table is available.

Per-rule outcomes are printed after rewriting:

```text
Mod injection outcomes: 33 of 33 rules landed
```

A rule that did not land gets its own warning with the reason. Under `--debug`, non-landed rules are also added to the failure window; a normal launch only interrupts for failed mod loads.

## Status model

| Status | Meaning |
| --- | --- |
| `Scanned` | Metadata accepted, not prepared yet. |
| `Initializing` | At least one phase ran, not all finished. |
| `Running` | All declared phases completed. |
| `Error` | Load or phase failure. |
| `Skipped` | Environment filter, dependency solve, duplicate id or load-control decision. |
| `Interrupted` | The host took over and chose not to continue the default flow. |

The manager is read-only after bootstrap. There is no dynamic load, unload or reload.

## Cold start and the native restart

The native layer can only attach while the process starts. On a cold launch without the profiler, `NativeRelaunch` restarts the process once, and the restarted process repeats this entire pipeline. `preLaunch` and `main` therefore must tolerate running twice in one launch, including any file or external state they create. See [Lifecycle](../Architecture/lifecycle.md#the-one-time-native-restart).

## Failure behavior

Mod loading is deliberately soft:

- A rejected manifest skips that mod.
- A missing or unmet dependency skips that mod and its dependents.
- A broken annotation is reported as an outcome, not a crash.
- A rule that does not match does not stop the game.
- A failure window appears only when a load failed and a desktop is available; non-landed rules alone do not interrupt a normal launch.

The log always contains the full list, so a headless server can be diagnosed from `logs/`.
