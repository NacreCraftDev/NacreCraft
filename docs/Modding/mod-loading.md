# Mod loading flow

This page follows a launch from the entry point's stage0 pass through `ModBootstrap.Run` to a mod whose `main` method has returned. It is the loader side of the story; the rewriting mechanics are in [Injection engine](./mod-injection.md).

The same ordinary mod format drives both passes. A mod is a dll with an embedded `ncmod.json`; there is no separate privileged or "special" mod format for touching the loader, the start assemblies or the kernel.

## Why the loader runs before the kernel

Kernel assemblies resolve on demand through `EmbeddedAssemblyLoader`. The first time a sub-library resolves, the loader can still replace its bytes; after that assembly is loaded the load-time window is gone.

Two groups do not fit that single window:

- **Kernel and gameplay assemblies** (`kernel/`) are resolved after the entry point, so the normal loader can rewrite them on demand.
- **Loader chain, start and main assemblies** (`NacreCraft.Hook`, `NacreCraft.ModLoader`, `NacreCraft.ServerStart` / `ClientStart` / `Loader`, and `NacreCraft.dll`) are already on disk, already referenced by the entry project, or loaded through `deps.json` before the normal loader runs. Once they are loaded, `ILRewrite` cannot touch them.

Stage0 closes that gap. Every entry point calls `Stage0Bootstrap.TryRun` before merging arguments or running `ModBootstrap.Run`. When the solved mod set contains at least one load-time rule, stage0 rewrites the loader chain and the entry point first, then runs the rewritten entry point in a private context. The rewritten loader performs the normal bootstrap with load-time rules already applied.

`NacreCraft.Boot` and `NacreCraft.Logging` are host infrastructure and are never rewritten. They stay in `AssemblyLoadContext.Default` so both passes share the log sink, early crash guard and stage0 state.

## Pipeline

```text
old entry Main (Default)
  open debug sink from --debug (without loading Config)
  EarlyCrashGuard.Install
  EmbeddedAssemblyLoader.Initialize
  Stage0Bootstrap.TryRun
    ├─ no ILRewrite rules → return false; continue below on the normal path
    └─ load old Hook/ModLoader into collectible ALC
       S1/S2 static scan + manifest validation
       S3 dependency solve
       ModHooks.Build against all modifiable NacreCraft assemblies + mods
       rewrite Hook, ModLoader, entry, main, targeted kernel and mod images
       unload old collectible ALC
       run rewritten entry Main in private Stage0EntryLoadContext
         (Boot/Logging still shared from Default)
```

Inside the rewritten entry, `Stage0Bootstrap.TryRun` returns false on the reentry flag and the normal sequence runs:

```text
  merge args
  ModBootstrap.Run(environment)
    S1/S2 static scan            ModScanner.ScanAll
    S3  dependency solve         ModDependencies.Solve
        embedded libraries       ModLibs.Register (loader context)
        rule assembly            ModHooks.Build(skipILRewrite: stage0 active)
        runtime inject           ModHooks.ApplyRuntimeInjects
    S5  prepare                  ModManager.PrepareMod
    S6  phases                   preLaunch for all, then main for all
        handoff                  NativeModSnapshot.Publish
  Launch → ServerMain.Run / ClientMain.Run
```

On the fallback path (no stage0 rewrite), the normal loader still performs the full rule build, rewriter installation and target preload itself, exactly as before.

## Stage0: the pre-entry pass

`NacreCraft.Boot.Stage0Bootstrap` lives in the immutable boot layer. It does not reference `Hook` or `ModLoader` at compile time; it loads the existing copies from the deploy layout with reflection so the old collectible context can unload after the plan is produced.

### When it runs

- The entry passes its assembly name (`NacreCraft.ServerStart`, `NacreCraft.ClientStart` or `NacreCraft.Loader`) and environment side.
- Stage0 scans `mods/`, solves dependencies and checks whether any solved mod declares hook, mixin or annotation rules. No rules means no stage0 work: it unloads and returns false.
- Only `ILRewrite` work triggers the rewrite pass. A mod with only `RuntimeInject` rules still returns to the normal path; `RuntimeInject` needs the live process and ReJIT.

### What it can target

The stage0 target list contains every managed assembly present in `kernel/`, `libs/` and the output root that belongs to NacreCraft, plus the entry assembly. `NacreCraft.Boot` and `NacreCraft.Logging` are excluded. This includes:

- `NacreCraft.Hook` and `NacreCraft.ModLoader` themselves;
- `NacreCraft.ServerStart`, `NacreCraft.ClientStart` and `NacreCraft.Loader`;
- the `NacreCraft` aggregate (`LaunchArgsFile`, kernel entry helpers and so on);
- every kernel/gameplay assembly in `kernel/`;
- mod assemblies when another mod targets them (mod-into-mod rules apply in stage0 too).

The type index used by `ModHooks.Build` is built from metadata only. Replacement classes are still resolved from mod disk metadata by the hook engine; no mod code runs in the old context.

### Rewrite and handoff

1. The old `Hook` and `ModLoader` load in a collectible `AssemblyLoadContext` (`isCollectible: true`). All old reflection handles stay local to a non-inlined helper; only strings, byte arrays and plain lists cross the boundary.
2. Stage0 builds the IL rewrite rules for the current environment and rewrites each targeted assembly image, the entry assembly, `Hook` and `ModLoader`.
3. Every solved mod assembly is also loaded into the final private context so a rewritten entry/loader method can resolve a replacement class before `ModBootstrap.Run` reaches mod preparation. A mod assembly targeted by another mod is rewritten with the rest of the images.
4. The old collectible context is unloaded. Stage0 creates `NacreCraft.Stage0.Entry` (`Stage0EntryLoadContext`, non-collectible) and preloads all rewritten images plus the mod assemblies into it. `Boot` and `Logging` are still returned from Default; every `NacreCraft` reference resolves to the private context's rewritten or on-demand image, never to a second copy from `deps.json`.
5. Stage0 records two `AppContext` markers: that load-time rewrite rules are pre-applied, and the target list used by the second pass. It invokes the rewritten entry assembly's `Main`.
6. The rewritten `Main` calls `TryRun` again; the reentry flag makes it return false. The rest of the entry runs inside the private context.

### Second pass marker

`ModBootstrap.Run` checks `Stage0Bootstrap.ILRewritePreapplied`. When true:

- `ModHooks.Build` is called with `skipILRewrite: true`; it validates and assembles only `RuntimeInject` rules and skips mixins, because every load-time target is already in the private context.
- `ModAssemblies.Load` and `ModLibs.Register` operate on the loader's own `AssemblyLoadContext` (the private context) instead of assuming Default. `ModAssemblies.Load` reuses the preloaded mod copy, preserving mod-into-mod rewrites.
- `ApplyRuntimeInjects` searches the loader's context first, so a stage0 entry assembly wins over the old host copy in Default, then falls back to other loaded contexts.
- Stage0 logs its own IL rewrite outcomes and problematic rules before the second pass runs. The second pass logs the remaining runtime rules and normal initialization lines.

If the stage0 plan cannot be built (for example a rewrite throws before anything has been loaded into a final context), stage0 logs a warning and returns false, leaving the normal single-phase path. Once stage0 has committed the private context, a fatal load error propagates rather than running a half-rewritten process.

## Normal bootstrap

### S1: static scan

`ModScanner.ScanAll` enumerates `*.dll` in the top level of the mods directory. For each file it opens a `PEReader`, checks for managed metadata, and looks for the embedded `ncmod.json` resource. A dll without that resource is not a mod and is ignored.

The scan also records:

- the assembly name and embedded resource names, used later for jar-in-jar resolution;
- the `AssemblyRef` list, used as load-order edges;
- annotated hook and mixin rules, scanned only when the mod references `NacreCraft.ModApi` or `NacreCraft.ModLoader`;
- annotations whose arguments could not be decoded, so they can be reported instead of silently disappearing.

No assembly is loaded. Duplicate mod ids are detected here; every copy is dropped, because keeping one would make the winner depend on file order.

The manifest is bound to the typed model with `JsonDocument` and the loader's own parser, not `JsonSerializer.Deserialize<T>`. Generic serializer metadata caching can pin a collectible stage0 context to the old loader's types, which would prevent the old context from unloading. On a stage0 launch this scan therefore runs twice: once in the old collectible context for the first pass and once in the rewritten loader for the second.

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

`ModLibs.Register` collects every `.dll` embedded in the solved mods and hooks the `Resolving` event of the loader's own `AssemblyLoadContext`. When an assembly cannot be resolved, the loader reads the matching resource from the mod and loads it. This is the jar-in-jar equivalent and must be registered before rules are assembled, because a replacement class may need its own dependencies while being read. On the stage0 path the loader is in the private context, so resolution attaches there rather than to Default.

### Rule assembly

`ModHooks.Build` sorts mods by id, then builds a type-to-assembly index from the modifiable assembly metadata and every mod's metadata. The managed NacreCraft assemblies are scanned first so a mod cannot shadow a kernel type by declaring the same name. On the stage0 path the assembly list is the stage0 target list, which includes Hook, ModLoader, the entry assemblies and the `NacreCraft` aggregate; the fallback path collects kernel plus non-boot managed assemblies itself.

For each mod:

1. Annotation hook rules are added first; manifest hook rules are added second. A rule that repeats an injection point already declared by the same mod is skipped, which makes the annotation win.
2. Each rule is filtered by its own `environment`.
3. `type`, `patchMode` and `placement` names are parsed. An unknown name is an error for that rule, not the whole mod.
4. The target type must exist in the index; otherwise the rule is reported as “in no known assembly”.
5. After stage0 only `RuntimeInject` rules continue; on the fallback path both modes continue. The rule is added to the engine, and the target assembly is recorded as an `ILRewrite` or `RuntimeInject` target.

When two mods claim the same injection point, the first in id order wins. The displaced rule is kept in the outcome list as `ConflictLost` rather than being silently dropped.

Mixins are assembled separately. A later mixin into the same target is allowed; only members whose names collide are skipped. Mixins are applied in stage0 when that pass runs; the second pass skips them because their targets are already loaded.

### Rewriter installation and preload

On the **fallback path** (no stage0 load-time work), if any `ILRewrite` or `RuntimeInject` target exists:

1. `ModAssemblies.Rewriter` and `EmbeddedAssemblyLoader.SetRewriter` are set to `hooks.Rewrite`. From this point, kernel and mod assemblies pass through the engine when loaded.
2. `PreloadReplacers` loads every assembly that contains a replacement method. The replacement must be resolvable when the target is rewritten.
3. `PreloadTargets` reads each target's bytes, rewrites them, and loads the result into the loader's context immediately.
4. `ApplyRuntimeInjects` handles `RuntimeInject` rules.

On the **stage0 path** the loader has already applied every `ILRewrite` and mixin, so it does not install a rewriter or preload `ILRewrite` targets again. It only runs `ApplyRuntimeInjects` when runtime targets remain. A target assembly that was already loaded outside the stage0 window cannot be rewritten by the fallback path; the loader logs that its injection rules are too late.

### S5: prepare

`ModManager.LoadAllModsAsync` registers every solved mod in the manager, stores the dependency graph, and then prepares each mod:

- `ModAssemblies.Load` loads the assembly in the loader's context, applying the rewriter if the assembly itself is an injection target; on the stage0 path it reuses the already preloaded assembly.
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
Stage0 ILRewrite outcomes: 7 of 7 rules landed
Mod injection outcomes: 0 of 0 rules landed
```

The first line belongs to stage0 when it ran; the second reports rules handled by the normal pass (runtime injection rules in that case). A rule that did not land gets its own warning with the reason. Under `--debug`, non-landed rules handled by the normal pass are also added to the failure window; a normal launch only interrupts for failed mod loads.

## Debug timing

- Both start entries open the debug log sink from `--debug` before stage0, using only `Log`. They deliberately do not read `DebugMode` from `Config` at that point, because `Config` may itself be a stage0 injection target.
- Stage0 applies load-time edits to `ServerStart`/`ClientStart`/`Loader`, `Config` and the `NacreCraft` aggregate before the rewritten entry continues. A mod can therefore rewrite `Program.BootMods`, `Program.Main`, `DebugMode` or `NacreCraftKernel` so debug mode is forced before or during the normal bootstrap.
- A mod's `preLaunch`/`main` entrypoint runs later, inside `ModBootstrap.Run`, after `BootMods` has already decided the early bootstrap log levels. Setting `DebugMode.IsEnabled = true` there affects later steps such as `NacreCraftKernel.Initialize`, but not the log lines already emitted before mod initialization.
- `NacreCraftKernel.Initialize` still reads `--debug` and the current `DebugMode.IsEnabled` and sets both log sinks before kernel startup.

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

The native layer can only attach while the process starts. On a cold launch without the profiler, `NativeRelaunch` restarts the process once, and the restarted process repeats stage0 and this entire pipeline. `preLaunch` and `main` therefore must tolerate running twice in one launch, including any file or external state they create. See [Lifecycle](../Architecture/lifecycle.md#the-one-time-native-restart).

## Failure behavior

Mod loading is deliberately soft:

- A rejected manifest skips that mod.
- A missing or unmet dependency skips that mod and its dependents.
- A broken annotation is reported as an outcome, not a crash.
- A rule that does not match does not stop the game.
- A stage0 plan failure logs a warning and falls back to the normal single-phase path before committing a final context.
- A failure window appears only when a load failed and a desktop is available; non-landed rules alone do not interrupt a normal launch.

The log always contains the full list, so a headless server can be diagnosed from `logs/`.
