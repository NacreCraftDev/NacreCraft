# Injection engine

NacreCraft injects at the IL level. A rule names an anchor in an existing method and a replacement method; the engine finds the anchor, rewrites the instruction stream with Mono.Cecil, and either writes the assembly bytes back before first load or submits the changed method body through ReJIT.

This page describes the engine. The rule syntax is in [Manifest reference](./mod-manifest.md#hook-rules), and when loading runs is in [Mod loading flow](./mod-loading.md).

## Two timings

| Mode | When | Mechanism |
| --- | --- | --- |
| `ILRewrite` | Before the target assembly is first loaded | `HookEngine.Rewrite` reads the PE, rewrites IL with Cecil, writes new bytes, and the loader installs those bytes. Kernel targets use `EmbeddedAssemblyLoader`/`PreloadTargets`; loader chain, entry, main aggregate and mod targets are rewritten by stage0 before the entry runs. |
| `RuntimeInject` | After the target is loaded and possibly JIT-compiled | `HookEngine.RewriteInMemory` rewrites the original bytes, `WireWriter` serializes each changed method, and `NativeInjector` calls `ncn_request_rewrite` in the native profiler, which submits the body to the CLR. |

`ILRewrite` is the default. `RuntimeInject` needs the native layer attached at process start; without it the batch is skipped with a warning.

### Stage0 for loader, start and main targets

An ordinary mod's rule does not need a different syntax for `NacreCraft.Hook`, `NacreCraft.ModLoader`, `NacreCraft.ServerStart` / `ClientStart` / `Loader` or the `NacreCraft` aggregate. Stage0 scans the same normal mods and rules, rewrites the loader chain and entry point in a collectible context, unloads the old context, and runs the rewritten entry point in a private `AssemblyLoadContext`. Boot and Logging stay shared in Default. The rewritten loader then skips `ILRewrite` rules because those bytes are already loaded; only `RuntimeInject` and mod phases remain. See [Mod loading flow](./mod-loading.md#stage0-the-pre-entry-pass).

`NacreCraft.Boot` and `NacreCraft.Logging` are host infrastructure and cannot be targets. Every other managed NacreCraft assembly is targetable. A replacement method in a mod assembly is preloaded into the same private context, so a rewritten loader or entry method can resolve it immediately.

## Rewrite pipeline

```text
rules (manifest + annotations)
  → RuleSet, indexed by anchor key
  → mixins applied first
  → method-body replacements
  → probes and marks
  → instruction-level rewrites
  → per-rule outcomes
```

The engine is sealed after its first use; rules cannot be added once rewriting has started. A rewrite pass:

1. Applies mixin rules for this assembly.
2. Indexes rules by hook type and anchor key.
3. Replaces `MethodBody` targets (at most one rule per method).
4. Instruments `Probe` and `Mark` targets.
5. Walks every instruction and applies `CallSite`, `CallArg`, `NewObj`, `FieldRead`, `FieldWrite`, `TypeCheck`, `Box`, `FunctionPointer`, `LocalRead`, `LocalWrite` and `Constant` rules.
6. Reports rules whose host type or method was not present.

## Anchor keys

Most hook types key on the *referenced* entity:

| Hook type | Key |
| --- | --- |
| `CallSite`, `CallArg`, `FunctionPointer` | `CalledType::Method` |
| `MethodBody`, `Probe`, `Mark`, `LocalRead`, `LocalWrite`, `Constant` | `HostType::Method` |
| `NewObj` | `ConstructorType::.ctor` |
| `FieldRead`, `FieldWrite` | `FieldType::Field` |
| `TypeCheck` | `CheckedType::check` |
| `Box` | `BoxedType::box` or `BoxedType::unbox` |

`inType` / `inMethod` narrow an instruction-level rule to one host method. Without them, the rule applies at every matching anchor in the assembly. Local and constant rules already name their host in `target`/`method`; they do not use `inType`.

`sliceFrom` / `sliceTo` narrow matching to the instructions between the first call to each named anchor. A missing endpoint makes the slice empty, so the rule does not land.

`ordinal` counts matches within the current host method, zero-based. Without it, every match is rewritten. If the host has fewer matches than the ordinal, the rule reports `OrdinalExceeded`.

## Hook types

The replacement is always a public static method. Reference-type parameters are declared as `object`; value types keep their real type. The engine checks parameter counts; the declared types must still be stack-compatible or the rewritten method is invalid.

| Type | Anchor | `Replace` replacement | Notes |
| --- | --- | --- | --- |
| `CallSite` | `call` / `callvirt` | Same parameters as the called method, including `this`; same return type. | The original call is gone; the replacement must reproduce it if needed. |
| `CallArg` | A call's argument | Host parameters plus the original argument value; returns the new value. | The original call still runs. `argumentIndex` is required; `this` is argument 0. |
| `MethodBody` | The target method | Same parameters as the target, including `this`; same return type. | Replaces the whole body with `ldarg…; call replacement; ret`. |
| `NewObj` | `newobj` | Constructor parameters; returns the constructed value. | |
| `FieldRead` | `ldfld` / `ldsfld` | Instance field: target object; static: no parameters. Returns the field value. | |
| `FieldWrite` | `stfld` / `stsfld` | Instance: target and value; static: value. Returns void. | |
| `TypeCheck` | `isinst` / `castclass` | The checked value; returns the result. | Key uses `::check` for both opcodes. |
| `Box` | `box` / `unbox.any` | The value; returns the boxed or unboxed result. | Key uses `::box` or `::unbox`. |
| `FunctionPointer` | `ldftn` / `ldvirtftn` | Static target: no parameters; virtual: the instance. Returns a function pointer. | |
| `Probe` | Host entry and every `ret` | `Begin()` returns a stamp; the named end method receives `(string label, long elapsed, …)`. | Does not replace the body. `locals` adds `ref` slots; a trailing `ref` context with a `bool Cancel` field can return early. |
| `Mark` | Host entry | One `string label` parameter, void return. | Reports that the method was entered, without timing. |
| `LocalRead` | `ldloc*` | No parameters; returns the local value. | Needs `localIndex`. |
| `LocalWrite` | `stloc*` | One parameter: the value being stored. | Needs `localIndex`. |
| `Constant` | `ldc.*` | No parameters; returns the replacement constant. | Needs `constantValue`; comparison is by boxed type, so `5` and `5L` differ. |

`Placement` changes the calling convention:

- `Replace` — the replacement takes the anchor's operands and produces the anchor's result.
- `Before` / `After` — the anchor stays; the replacement is called with the *host method's* parameters (including `this`) and returns void. `After` inserts immediately after the anchor, before the next instruction.

`CallArg` is always a replace-style transform of one argument; it does not use `Placement`.

## Method bodies and inlining

A `MethodBody` replacement requires the target method to have exactly one entry. The engine sets `MethodImplAttributes.NoOptimization` on the target:

- the method is not inlined into callers;
- it is not eligible for tiered compilation, so a Tier 1 recompile cannot reset the entry point away from the rewritten body.

Only one `MethodBody` rule can land on a method. Rules are ordered by `priority` (higher first), then by source mod id. The losers are reported as `ConflictLost`. Probes and marks attached to the same method are also displaced, because the instructions they hooked no longer exist.

`Probe` and `Mark` do not replace the body, so they stack: each adds its own calls. Priority only controls insertion order.

## Call argument analysis

`CallArg` must find the instructions that pushed the selected argument. It walks backwards from the call, using each instruction's stack effect, until one argument's worth of values is accounted for. It refuses when:

- the stack effect cannot be determined;
- the expression spans a branch or `ret`/`jmp`/`endfinally`/`endfilter`;
- the instruction after the argument is a branch target or an exception-handler boundary, because an inserted callback would be entered with a different stack on that path.

A refused argument reports `SkippedByBoundary`. The callback receives the host parameters and the original argument, and its return value replaces the argument on the stack.

## Mixins

A mixin rule moves members from a source class in the mod's assembly into a target type:

- fields, properties, events and methods are moved;
- constructors are merged;
- moved methods have their bodies redirected to the target type;
- when `interfaces` is declared, moved public instance methods are marked virtual and `newslot` so interface dispatch can find them;
- the source class is left as an empty shell and should not be used by mod code.

Mixins are applied before instruction rules, so members moved in can themselves be targets of later rewrites. A later mixin into the same target is allowed; only same-named members are skipped.

## Replacement resolution

The replacement method is resolved from metadata, not by loading the replacement assembly. `HookEngine.RegisterReplacementPath` lets Cecil read the type and method signature from disk. This breaks the cycle where loading the replacement would resolve the target assembly while it is still being rewritten, which would re-enter the resolver and rewrite it again.

The replacement method is matched first by exact parameter count, then by name. A signature mismatch reports `SignatureMismatch`; the rule does not land and the host is left untouched.

## Runtime injection

`RuntimeInjector` rewrites the original bytes with only `RuntimeInject` rules, collects the methods whose bodies changed, serializes each one, and calls the native layer:

```text
ncn_request_rewrite(moduleName, typeName, methodName, body, size)
```

The native layer asks the CLR to replace the method body. The module is identified by the assembly's simple name, which works for kernel assemblies that were loaded from a byte stream and have no disk path. The original bytes are read from the disk path when the assembly has one, otherwise from the kernel directory.

Runtime injection sees the original assembly bytes, not changes made by `ILRewrite`. If both modes target the same assembly, the runtime body overwrites the load-time changes for methods that both touch; the loader warns about this combination. On a stage0 launch, load-time changes have already been installed into the private context before the runtime batch runs; the runtime batch still reads original bytes from disk, so the same overlap rule applies.

## Outcomes

Every rule ends as one of:

| Outcome | Meaning |
| --- | --- |
| `Applied` | The rule landed at least once. |
| `NoAnchor` | No matching anchor in the assembly. |
| `NoSuchMethod` | The host type exists, the method does not. |
| `HostNotFound` | `inType` does not exist. |
| `HostNotRewritable` | The target has no body (abstract, P/Invoke). |
| `ConflictLost` | Another rule claimed the same body or injection point. |
| `OutOfWindow` | A runtime target was not loaded when injection ran. |
| `OrdinalExceeded` | Fewer matches than the declared ordinal. |
| `ConstantTypeMismatch` | The constant's boxed type differs. |
| `SignatureMismatch` | The replacement signature does not fit. |
| `SkippedByBoundary` | A call argument could not be isolated safely. |
| `SkippedUndecodable` | An annotation argument could not be decoded. |

The loader prints one line per non-landed rule after the rewrite pass. Use `--debug` to see the rule table and detail lines.

## Hard limits

- The boot layer is immutable: `NacreCraft.Boot` and `NacreCraft.Logging` are excluded from the injectable assembly set and stay in `AssemblyLoadContext.Default`.
- `Hook`, `ModLoader`, the `ServerStart`/`ClientStart`/`Loader` entries, the `NacreCraft` main aggregate, `Config` and all kernel/gameplay assemblies are valid `ILRewrite` targets through ordinary mod rules. Stage0 rewrites the loader chain and entry before they execute; the normal loader handles kernel targets before first load.
- A fallback-path target assembly that was already loaded before `PreloadTargets` cannot be rewritten; on the stage0 path those assemblies are read from disk and rewritten before the entry runs.
- `RuntimeInject` requires the native profiler. Without it the batch is skipped. On a stage0 launch it searches the loader's private context first, so a rewritten entry assembly wins over the old host copy.
- Injection is per method body, not per generic instantiation. A generic method's shared body is rewritten once.
- The engine does not add new metadata members, fields or types. Mixins move existing members; content registration adds blocks and items through the registry, not through IL.
- Rewritten IL must be verifiable enough for the JIT. A stack mismatch produces invalid IL and takes the process down on first call; the engine's signature and stack checks exist to catch the common cases before that point.
