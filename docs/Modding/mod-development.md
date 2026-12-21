

# Mod Development
A NacreCraft mod is a .NET 10 class library that carries its declaration as an embedded `ncmod.json` resource. Before the kernel starts, the loader scans the runtime's `mods/` folder, reads every manifest statically, solves dependencies and calls the entrypoints of each mod in load order. A mod runs inside the game process; there is no sandbox, so a crash or a blocked thread takes the whole side down with it.

This page covers prerequisites, project creation and the manifest. [Entrypoints and builds](./mod-development-code.md), [ModApi, dependencies and injection](./mod-development-advanced.md) and [Packaging and troubleshooting](./mod-development-shipping.md) continue from here. The API surface itself is listed in [ModAPI](./modapi.md); diagnostics are explained in [Error codes](../Error%20Codes/error-codes.md).

## Prerequisites

- The .NET 10 SDK.
- `pit`, installed as described in [PIT](../PIT/pit.md#install).
- A NacreCraft runtime. `pit runserver` and `pit runclient` fetch and stage one on the first run, or a project can point at a local kernel folder through `<Sources Directory="...">` in its `.ncproj`.

Mods target `net10.0` and compile against the kernel assemblies pit lays down under `Build/kernel`. Those assemblies are compile-time references only; at runtime the process supplies them. Never copy kernel assemblies into a mod.

## Create a project

```bash
pit new ExampleMod
cd ExampleMod
```

`pit new` creates a subdirectory named after the mod. `pit init` initializes the current directory instead, which is what an existing source folder wants. Both accept the same fields: name, id, description, authors, homepage, sources and license.

| Generated path | Purpose |
| --- | --- |
| `ncmod.json` | The manifest, embedded into the assembly as the `ncmod.json` resource |
| `ExampleMod.csproj` | A plain SDK-style project referencing `Build/kernel/*.dll` |
| `ModEntry.cs` | The entry class, plus the per-side partial files |
| `icon.png` | The default icon, generated from the mod name |
| `Build/kernel/` | The compile-time kernel references |

`pit new ExampleMod --upgrade` converts the project to a `.ncproj` immediately, removing the csproj. A `.ncproj` project is built by pit directly and gains tasks, deploy targets and access to the machine configuration; see [Project config](../PIT/pit-project.md). Without one, `pit build` falls back to `dotnet build`.

Build settings a project does not write come from the machine `Config.ncproj`, then from the built-in `Config.ncproj`. The first run writes the complete built-in file to the user directory, so `Configuration`, `Output`, `Optimize`, the kernel source and the rest have a visible home; see [Global config](../PIT/pit-config.md).

The template ships the kernel references in `Build/kernel`, including `NacreCraft.ModLoader.dll`; `pit build` refreshes the folder from the kernel it runs against. Run a build once before opening the project in an editor if the references look stale.

## The manifest

`ncmod.json` is read twice: pit validates it during a build, and the loader reads it from the assembly's embedded resources at startup. The manifest has no version field: `schemaVersion` was removed, and a residual copy is ignored. The v1 `entry` field is gone; an old manifest that still carries it gets a warning and the field is ignored, so the type has to move under `entrypoints`.

```json
{
  "id": "example-mod",
  "version": "1.0.0",
  "name": "Example Mod",
  "description": "What the mod does, one line.",
  "authors": ["Example Author"],
  "contributors": [],
  "license": "MIT",
  "contact": {
    "homepage": "https://example.com",
    "sources": "https://github.com/example/example-mod",
    "issues": "https://github.com/example/example-mod/issues"
  },
  "icon": "icon.png",
  "environment": "both",
  "entrypoints": {
    "preLaunch": ["Example.EarlyEntry"],
    "main": ["Example.ModEntry"],
    "client": ["Example.ClientEntry"],
    "server": ["Example.ServerEntry"]
  },
  "depends": {
    "nc-loader": ">=0.1",
    "other-mod": "^1.2"
  },
  "provides": ["example-alias"],
  "breaks": { "old-mod": "<2.0" },
  "conflicts": { "rival-mod": ">=1.0" },
  "hooks": [],
  "mixins": []
}
```

| Field | Required | Meaning |
| --- | --- | --- |
| `id` | yes | The identity dependency resolution uses. Lowercase letters, digits, `-`, `_` and `.` are the suggested shape; an id outside it only gets a warning, not an error |
| `version` | yes | The version constraints are checked against. An empty version fails the build and the load |
| `name` | no | Display name; falls back to `id` |
| `description` | no | One line shown on the mods page |
| `authors`, `contributors` | no | Lists of names |
| `license` | no | A license identifier |
| `contact` | no | `homepage`, `sources` and `issues` strings |
| `icon` | no | Embedded resource name of the icon; empty means the conventional `icon.png` |
| `environment` | no | `both`, `client` or `server`; default `both`. An unknown value is treated as `both`, and pit warns about it |
| `entrypoints` | no | Phase name to a list of entrypoint type full names. A library mod can leave it out; a runnable mod needs at least `main` |
| `depends` | no | Mod id to version constraint. A missing or unmatched dependency skips this mod |
| `provides` | no | Alias ids another mod may name in `depends` instead of this mod's id |
| `breaks` | no | Mod id to version constraint. When a matching mod is present, this mod is skipped |
| `conflicts` | no | Mod id to version constraint. A match is reported as a warning; both mods still load |
| `hooks` | no | Injection rules, described under [Injecting into kernel code](./mod-development-advanced.md#injecting-into-kernel-code) |
| `mixins` | no | Member-moving rules |

Fields the loader does not know are ignored. The removed v1 `entry` field is ignored with a warning, and a residual `schemaVersion` is ignored too. `pit build` validates the field table before compiling and reports the problems as `manifest.*` codes, so a manifest the loader would reject normally fails the build first. Duplicate ids across a folder are left to the loader, which is the only side that sees every mod at once.
