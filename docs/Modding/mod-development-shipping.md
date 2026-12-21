# Mod Development — Packaging and troubleshooting

## Packaging and distribution

`pit build` produces one dll with `ncmod.json` embedded. With `SharedDependencies` on, the built-in default, third-party dependencies are embedded into the assembly and assemblies the kernel already ships are left out, so the mod is a single file. A project that must carry its own copy of a shared assembly sets `<Build SharedDependencies="false" />`, and `<NoEmbed Include="..." />` names assemblies that are never embedded.

Copy the dll into the runtime's `mods/` folder, or let `<Deploy To="run/mods" />` do it after every build. The loader scans that folder at startup; there is no install step and no hot reload.

Mods are distributed either as source or as a built dll. Source distribution recompiles against the current kernel and is the safe choice while the kernel is moving. A binary mod keeps working across kernel versions only as far as its calls still resolve: the ModApi wrappers are the stable surface, while content subclasses (`BlockBehaviour`, `Item`) and injection rules name kernel types and can break on a rename. The [mod repository](./mod-repository.md) describes how a built file is published and served.

## Troubleshooting

| Symptom | Check |
| --- | --- |
| The mod does not appear in the mods list | `id` and `version` are non-empty, and the dll actually carries the `ncmod.json` resource |
| The mod is skipped with a dependency line | The dependency is in `mods/`, its version satisfies the constraint, and its id is not shadowed by a `provides` alias |
| `entrypoint type ... not found` | The manifest uses the full type name, including the namespace, and the type is in this mod's assembly |
| `entrypoint ... does not implement ...` | The type is listed under a phase whose interface it does not implement |
| `lacks a public parameterless constructor` | The entrypoint class is `public` and has a parameterless constructor |
| Two mods with the same id both fail | The loader rejects duplicates; rename one id |
| The build passes but the loader still rejects the mod | The build sees one project. Duplicate ids, dependency constraints and the entrypoint interface are checked by the loader at startup |
| A facade is null or throws in `main` | The kernel has not started yet; move that code to the `client` or `server` phase, or to an event callback |
| The game dies with no mod error | Mods run in-process; a stack overflow, an infinite loop or `Environment.Exit` takes the side down. Check the log for the last line before the exit |

## Next steps

- [ModAPI](./modapi.md): the facade, event, content, capability, network, pack and loader reference.
- [PIT commands](../PIT/pit-commands.md): every tool and its parameters.
- [Project config](../PIT/pit-project.md): build, packages, deploy, tasks and bootstrap configs.
- [Error codes](../Error%20Codes/error-codes.md): what pit's diagnostics mean and how to override them.
