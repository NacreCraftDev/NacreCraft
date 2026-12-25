# Manifest reference

Every mod carries an embedded resource named `ncmod.json`. The loader reads it from the PE resource table with `MetadataReader`, validates the shape, and uses it for identity, dependency solving, phase entrypoints and injection rules.

The current contract is the v2 shape: a phase table under `entrypoints`. The `schemaVersion` field is accepted but not inspected by the runtime loader; the presence of `entrypoints` is what makes a manifest v2. The old `entry` field is ignored with a warning.

## Complete example

```json
{
  "schemaVersion": 2,
  "id": "example-mod",
  "version": "1.0.0",
  "name": "Example Mod",
  "description": "Adds a note block that answers questions.",
  "authors": ["Example"],
  "contributors": [],
  "license": "MIT",
  "contact": {
    "homepage": "https://example.invalid",
    "sources": "https://example.invalid/src",
    "issues": "https://example.invalid/issues"
  },
  "icon": "icon.png",
  "environment": "both",
  "entrypoints": {
    "main": ["example.ModEntry"],
    "server": ["example.ServerEntry"]
  },
  "depends": {
    "nacrecraft-modapi": ">=0.1.0",
    "nc-loader": ">=0.1.0"
  },
  "provides": ["example-api"],
  "breaks": {},
  "conflicts": {},
  "hooks": [
    {
      "target": "NacreCraft.Game.Server.ServerBlockUpdates",
      "method": "SetBlock",
      "type": "CallArg",
      "patchMode": "ILRewrite",
      "argumentIndex": 3,
      "inType": "NacreCraft.Game.Server.ServerBlockUpdates",
      "inMethod": "PlaceHeldBlock",
      "replaceType": "example.DiamondPlacer",
      "replaceMethod": "OnSetBlock",
      "environment": "server"
    }
  ],
  "mixins": [
    {
      "target": "NacreCraft.Game.World.Level.Level",
      "source": "example.LevelExtension",
      "interfaces": ["example.ILevelExtension"]
    }
  ]
}
```

## Identity and metadata

| Field | Type | Required | Rules |
| --- | --- | --- | --- |
| `id` | string | yes | Non-empty. Lowercase letters, digits, `-`, `_` and `.` are the suggested shape; anything else loads with a warning. Used for dependency relationships and duplicate detection. |
| `version` | string | yes | Non-empty. Compared by the dependency constraints. |
| `name` | string | no | Display name; falls back to `id`. |
| `description` | string | no | One line. |
| `authors` | string array | no | |
| `contributors` | string array | no | |
| `license` | string | no | |
| `contact.homepage`, `contact.sources`, `contact.issues` | string | no | |
| `icon` | string | no | Embedded resource name. When absent or missing, the loader falls back to an embedded `icon.png` or `*.icon.png`. |
| `schemaVersion` | number | no | Accepted and ignored by the loader. |
| `entry` | string | no | Removed field. Present produces a warning and has no effect. |

Unknown fields are ignored.

## Environment

`environment` is `both`, `client` or `server`; the default is `both`. An unrecognized value warns and is treated as `both`. A mod that does not match the running side is skipped before any assembly is loaded and never has a phase called.

The same value can be set on a hook rule. This matters when a manifest is shared by both sides: a rule that targets a server type would otherwise fail on the client with “target is in no known assembly”.

## Entrypoints

`entrypoints` maps a phase name to an array of type full names in the mod's own assembly:

| Phase | Interface | Method |
| --- | --- | --- |
| `preLaunch` | `INcPreLaunchInitializer` | `OnPreLaunch()` |
| `main` | `INcModInitializer` | `OnInitialize()` |
| `client` | `INcClientModInitializer` | `OnInitializeClient()` |
| `server` | `INcServerModInitializer` | `OnInitializeServer()` |

An unknown phase warns and is dropped. A non-array value fails the manifest. Duplicate type names in one phase warn and keep one. At load time the type must exist, implement the phase interface, and have a public parameterless constructor; any failure marks the mod failed before its phases run.

`preLaunch` and `main` are invoked by the loader during bootstrap. `client` and `server` are driven by ModApi when that side is up.

A main-phase entrypoint may also declare a duck-typed `Exit` method (public, no parameters, `void` or `Task`). `ModManager.ShutdownAsync` recognizes it, but the current server and client shutdown paths do not call it yet; process exit is the only guaranteed end of a mod's lifetime.

## Dependencies

`depends`, `breaks` and `conflicts` are objects mapping a mod id (or a `provides` alias) to a version constraint string.

- `depends` — a missing dependency or an unmet constraint skips the declaring mod with a named line. The virtual id `nc-loader` stands for the loader itself; its version comes from the kernel assembly.
- `provides` — additional ids this mod answers to. A later mod claiming the same alias is ignored with a line.
- `breaks` — if a matching mod and version are present, this mod is skipped.
- `conflicts` — a matching mod and version only produces a warning; both mods keep loading.

Version constraint syntax:

| Form | Meaning |
| --- | --- |
| `*` or empty | any version |
| `1.2.3` | segment prefix match; `1.2` matches `1.2.3` and `1.2` |
| `=1.2.3` | exact match after zero-padding; `=1.2` also matches `1.2.0` |
| `!=1.2.3` | negation of exact |
| `^1.2.3` | same major and not below the baseline; when the major is 0, compare the minor |
| `>=`, `<=`, `>`, `<` | comparison against the baseline |
| `a,b` | both must hold |
| `a` \|\| `b` | either must hold (`\|\|` splits first, then commas) |

Each segment takes its leading digits, so `26.2-nacrecraft` compares as `26.2`.

Assembly references between mods also become load-order edges. If mod A references mod B's assembly, B is prepared before A even without a `depends` entry.

## Hook rules

A hook rule names an anchor in an existing assembly and a replacement method.

| Field | Type | Default | Meaning |
| --- | --- | --- | --- |
| `target` | string | required | Full type name of the anchor; may be in a kernel assembly, `NacreCraft`, `Hook`, `ModLoader`, the start/loader entry or another mod. |
| `method` | string | required | Method name. Constructors use `.ctor`. |
| `type` | string | `CallSite` | `CallSite`, `MethodBody`, `NewObj`, `FieldRead`, `FieldWrite`, `TypeCheck`, `Box`, `FunctionPointer`, `Probe`, `Mark`, `LocalRead`, `LocalWrite`, `Constant` or `CallArg`. |
| `patchMode` | string | `ILRewrite` | `ILRewrite` before first load, or `RuntimeInject` through the native ReJIT path. |
| `replaceType` | string | required | Full name of the class containing the replacement method. |
| `replaceMethod` | string | required | Replacement method name. |
| `label` | string | none | Probe/Mark label; for Probe it is passed to the end callback. |
| `ordinal` | number | all | Which match in the host method to rewrite, zero-based. Absent rewrites every occurrence. |
| `argumentIndex` | number | none | CallArg only: which argument to rewrite, `this` counts as 0 for instance calls. |
| `sliceFrom`, `sliceTo` | string | none | Narrow matching to between the first call to these `Type::Method` anchors. |
| `inType`, `inMethod` | string | none | Host restriction. Both may be omitted. |
| `placement` | string | `Replace` | `Replace`, `Before` or `After`. |
| `localIndex` | number | none | LocalRead/LocalWrite only: which local slot. |
| `locals` | number array | none | Local slots handed to a Probe callback. |
| `priority` | number | engine default | Ordering among rules on the same host; higher first. Manifest only. |
| `constantValue` | JSON value | none | Constant only: the value to match. JSON numbers bind to `int`, `long` or `double` by range. |
| `environment` | string | `both` | `both`, `client` or `server`. |

`replaceType` and `replaceMethod` must describe a public static method. Reference-type host parameters are declared as `object`; value types keep their real type. Return and parameter count depend on the hook type and placement; see [Injection engine](./mod-injection.md).

Ordinary mods use the same manifest field set for every managed NacreCraft assembly except the immutable host layer `NacreCraft.Boot` and `NacreCraft.Logging`. Rules targeting `Hook`, `ModLoader`, `ServerStart`/`ClientStart`/`Loader`, `NacreCraft` or `Config` are applied by stage0 before the entry runs; rules targeting kernel/gameplay assemblies are applied before first load. No special manifest marker or mod class is needed.

The same rule can be written as an annotation on the replacement method. Annotation rules are processed before manifest rules; when both declare the same target, method and hook type, the annotation wins.

## Mixin rules

| Field | Type | Meaning |
| --- | --- | --- |
| `target` | string | Full name of the type receiving the members. |
| `source` | string | Full name of the class in the mod's own assembly whose members move. |
| `interfaces` | string array | Interfaces the target should also implement. |

After the move the source class is an empty shell and should not be used by mod code. Moved instance methods are marked virtual and `newslot` when interfaces are declared, so interface dispatch can find them.

## Validation and failure levels

The scan reports two levels:

- **Fatal** (the mod is skipped): missing or empty `id`/`version`, invalid JSON, `entrypoints` not an object, a phase value not an array, an entrypoint element not a non-empty string, `depends`/`breaks`/`conflicts` not an object of string values, `provides` not an array of strings, or a typed-model deserialization failure.
- **Warning** (the mod still loads): malformed id shape, unknown environment, unknown phase name, duplicate entrypoint type, `entry` present, duplicate id across files (all copies dropped, which is fatal for each).

The same checks exist in PIT's manifest checker, so `pit build` and the runtime report the same field names.

## Manifest versus annotations

- Use the manifest for dependency, environment and metadata, and for rules that need `priority`.
- Use annotations for rules that sit next to their replacement method; they follow renames and cannot misspell the replacement class or method.
- Both are read statically. No assembly is loaded during the scan.

See [Mod loading flow](./mod-loading.md) for what happens to these fields after validation.
