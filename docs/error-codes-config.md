# NC Error Codes — Config, manifest and injection

## Project config codes

These come from reading `.ncproj` and the machine-wide `Config.ncproj`. They are warnings by default: the reader ignores the bad field and keeps building, so the value from the next configuration layer applies, unless the code says otherwise.

| Code | Level | Meaning |
| --- | --- | --- |
| `NCP001` | warning | Unknown element; ignored, usually a typo or a newer pit |
| `NCP002` | warning | Unknown attribute on a known element; the value is ignored |
| `NCP003` | warning | Invalid value; ignored, so the machine or built-in `Config.ncproj` value applies |
| `NCP004` | warning | Missing required attribute; the entry is skipped |
| `NCP005` | warning | Duplicate declaration; the later one wins |
| `NCP006` | warning | Unsupported task step; ignored while the task's other steps run |
| `NCP007` | warning | Unknown config version; the reader uses the rules it knows |
| `NCP008` | error | A bootstrap config references another bootstrap; the file is refused |

## Manifest codes

`pit build` validates `ncmod.json` against the manifest contract before compiling. Most of these are shared vocabulary with the loader: the loader reports the same facts as startup lines, while pit reports them as coded diagnostics with a span in `ncmod.json`.

| Code | Level | Meaning |
| --- | --- | --- |
| `manifest.id.empty` | error | No usable `id`; dependency resolution cannot address the mod |
| `manifest.version.empty` | error | No `version`; constraints cannot be checked against it |
| `manifest.entry.deprecated` | warning | The removed v1 `entry` field is present and ignored |
| `manifest.id.format` | warning | The id works but is awkward to write in a `depends` table |
| `manifest.environment.unknown` | warning | Not `both`, `client` or `server`; the loader treats it as `both` |
| `manifest.entrypoints.invalid` | error | `entrypoints` is not an object of phase to non-empty string list |
| `manifest.entrypoints.unknown` | warning | A phase key the loader does not know; ignored |
| `manifest.entrypoints.duplicate` | warning | The same type is listed twice under one phase; kept once |
| `manifest.depends.invalid` | error | A `depends` value is not a version constraint string |
| `manifest.breaks.invalid` | error | A `breaks` value is not a version constraint string |
| `manifest.conflicts.invalid` | error | A `conflicts` value is not a version constraint string |
| `manifest.provides.invalid` | error | `provides` is not a list of mod ids |

The manifest has no version field: `schemaVersion` was removed and a residual copy is ignored. `manifest.id.duplicate` belongs to the loader because only it sees every mod in the folder at once; pit leaves that case alone during a single-project build. The remaining shape checks use the same vocabulary, and the loader enforces the same shapes with plain startup lines.

## Injection codes

| Code | Level | Meaning |
| --- | --- | --- |
| `NCH` | error or warning | A hook or mixin rule names a type, method, form or argument the loader cannot use, or a manifest section is shaped wrongly. The label and note identify the broken part. The rule is checked against the same references the runtime uses, so it fails at build time rather than at startup |

`pit hook` checks every rule in the project and exits non-zero when one is an error. `pit add hook` writes a rule and then validates it. A rule that targets a type absent on one side needs `environment` set, otherwise the check reports it on the side where the target does not exist.
