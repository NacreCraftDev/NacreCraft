# NC Error Codes — Checks, compiler and loader

## Code checks

| Code | Level | Meaning |
| --- | --- | --- |
| `NC0001` | error | The sources use a type the template catalog does not declare. Either the type does not exist in this kernel, or the assembly that declares it is not referenced |
| `NC0002` | warning | The type is declared but the member is not. The catalog can lag behind the kernel, so this is a warning; the note names the member to check |
| `NC0005` | warning | A value from a packet, file or client reaches a dangerous memory-safety api. The note carries the path the value took; `pit build --taint` enables the check |
| `NC0006` | warning | The process runs on an architecture other than x64 or arm64. The build or launch continues, but the output or the game may behave differently on a supported platform |

`NC0001` and `NC0002` come from the api catalog in `NacreCraftTemplate.yaml`. An api that works but is not in the catalog is still reported as unknown, so the fix is to add it to the catalog rather than to silence the code.

`NC0005` is off unless `--taint` is passed. It is a data-flow report, not a proof: a warning means a path exists, and the note shows the calls that carry the value so the path can be broken or sanitized.

`NC0006` is reported once per run. A build on an unsupported architecture still produces the assembly, but the compiler, runtime and reference set available there are not the ones NacreCraft ships for, so the result may not behave the same on x64 or arm64. `runserver` and `runclient` print the same code and continue, since the kernel and its native layer may fail before the game starts. `-A NC0006` silences it; `-D NC0006` makes a build fail on it, while a launch still continues because the warning is not a build error.

### Retired codes

Earlier builds also documented `NC0003` (memory safety policy) and `NC0004` (call cycle policy). Both checks were removed: the runtime now handles stack overflow itself, and a call cycle is a property to inspect rather than a build failure. Use `pit callgraph` to see cycles and `pit build --taint` for unsafe data flows. A project that still overrides `NC0003` or `NC0004` with `-A`/`-W` is not harmed, but the override has nothing to act on.

## Compiler and analyzer codes

Codes from the C# compiler and from analyzers pass through unchanged:

- `CS####` from Roslyn, for example `CS0103` or `CS0246`. `pit explain CS0103` points at the Microsoft compiler-message reference instead of inventing a description.
- `CA####`, `IDE####` and `RCS####` from analyzers. The Roslynator rules run only with `pit build --lint`; editor-only hints are skipped and the output is capped at 500 diagnostics.
- Analyzer codes from packages the project references keep their own prefixes.

A compiler error is an error, a compiler warning is a warning, and `-A`/`-W`/`-D`/`-F` work on these codes the same way they work on pit's own. `--error-count` counts them together with pit's errors.

## Loader startup lines

The loader does not print pit diagnostics; it reports one line per problem while it scans and solves the folder. These lines do not have `pit explain` text, but they use the same manifest vocabulary and the same facts.

| Line | Meaning |
| --- | --- |
| `Mod manifest id empty` / `Mod manifest version empty` | The mod cannot participate in dependency resolution and is skipped |
| `Mod id duplicate {id}: {a} vs {b}, all skipped` | Two dlls claim the same id; neither loads |
| `Mod dependency missing {dep} required by {id}` | A `depends` entry names a mod that is not in the folder |
| `Mod dependency unmet mod {id} requires dependency {dep} {constraint} but found {version}` | The dependency is present but its version does not satisfy the constraint |
| `Mod dependency {dep} was skipped, {id} skipped too` | The skip closure reached a dependent |
| `Mod dependency cycle {a} -> {b} -> {a}; {a}, {b} skipped` | The depends and assembly-reference edges form a cycle; only its members are skipped |
| `Mod breaks conflict {id} declares breaks {dep} {constraint}, found {target} {version}; {id} skipped` | A `breaks` entry matched |
| `Mod conflict warning {id} declares conflicts {dep} {constraint}, found {target} {version}` | A `conflicts` entry matched; both mods still load |
| `mod {name} entrypoint type {type} not found` | The full type name in `entrypoints` does not resolve in the mod assembly |
| `mod {name} entrypoint {type} does not implement {interface}` | The type does not implement the interface of its phase |
| `mod {name} entrypoint {type} lacks a public parameterless constructor` | The loader cannot instantiate the entrypoint |
| `mod {name} {phase} failed {message}` | An entrypoint threw; the mod is marked `Error` and the rest continue |

A missing dependency and a version mismatch are different fixes: the first is a missing file or a wrong id, the second is a version constraint or a stale dependency. Both name the mod that has to change.

## Related

- [Mod Development](../Modding/mod-development.md): the manifest, entrypoints and dependency rules in context.
- [ModAPI](../Modding/modapi.md): the api catalog and the loader API.
- [PIT commands](../PIT/pit-commands.md#diagnostics): the output formats and the diagnostic options in the build section.
