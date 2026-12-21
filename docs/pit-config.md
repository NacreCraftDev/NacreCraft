# PIT Global Config

`Config.ncproj` is the machine-wide configuration. It sits beside the `Server/`, `Client/` and `Update/` caches — `%LOCALAPPDATA%\NacreCraft\pit` on Windows, `~/.local/share/NacreCraft/pit` on Linux, `~/Library/Application Support/NacreCraft/pit` on macOS.

pit carries a complete built-in `Config.ncproj` inside the tool. On first use it writes that file to the user directory, so every default is visible and editable. The built-in copy stays underneath the user file: a value the user file writes wins, and a line the user deletes falls back to the built-in value.

The machine config is not a project. It is the default and implicit layer that every project is built on.

## Precedence

From most specific to least specific:

1. The project `.ncproj`.
2. The nearest `Directory.NcProject.yml` above the project, for the `check` and `build` sections.
3. The machine `Config.ncproj`.
4. The built-in `Config.ncproj` embedded in pit.

The first two layers only exist when a project is being built. Commands that work outside a project — `runserver --refresh`, `runclient --refresh`, `template`, `clean` — read the machine config on its own.

## What merges how

- Scalar settings merge field by field: `Check`, `Build`, `Server`, `Client`, `Sources`, `Template` and `PackageSource`. A project that writes only `<Build Nullable="false" />` still takes `Configuration`, `Output`, `Optimize` and every other build field from the machine config, then from the built-in defaults.
- A field the project writes wins, even when it writes the same value as the default.
- `Directory.NcProject.yml` applies field by field to `check` and `build`, between the project and the machine config.
- `NoWarn`, `WarningsAsErrors` and `WarningsNotAsErrors` accumulate from the built-in file through the machine config and the directory props to the project, with duplicate ids removed.
- Collections — `Packages`, `Deploy`, `References`, `Exclude`, `InternalsVisibleTo`, `AvaloniaResources`, `EmbeddedResources` — fall back whole. A project that declares one uses its own list; one that does not inherits the machine list.
- `Tasks` and `Tools` are not inherited from the machine config into a project. A project declares its own under its `.ncproj`; the machine config declares global ones. Both kinds resolve before built-in tools, as described in [Tools and plugins](./pit-tools.md).

## Built-in defaults

The embedded file currently supplies:

| Section | Values |
| --- | --- |
| `Check` | `LangVersion=latest` |
| `Build` | `Configuration=Release`, `Output=Build/out`, `OutputType=Library`, `DependsOnModApi=true`, `SharedDependencies=true`, `Nullable=true`, `ImplicitUsings=true`, `AllowUnsafeBlocks=false`, `Optimize=true`, `CheckForOverflowUnderflow=false`, `PlatformTarget=AnyCPU`, `WarningLevel=4`, `TreatWarningsAsErrors=false`, `Deterministic=true`, `EnableNETAnalyzers=true`, `AnalysisLevel=latest`, `EnforceCodeStyleInBuild=false`, `DebugType=portable`, `DebugSymbols=true`, `GenerateDocumentationFile=false`, `EmitCompilerGeneratedFiles=false` |
| `Server` | empty `Cache` and `Args`, `Debug=false` |
| `Client` | empty `Args`, `Version` and `Jar`; the version follows the kernel |
| `Sources` | the official release server folder, `index.txt`, `sha256-lines` |
| `Template` | the official template catalog |
| `PackageSource` | `https://api.nuget.org/v3/index.json` |

The file is written with all of these values, so changing one is a normal edit. Deleting a line restores the embedded value.

## Example

```xml
<ncproj version="1">
  <!-- a partial machine file: everything else stays on the built-in defaults -->
  <Build Nullable="false" />

  <Server Args="--nogui" />

  <Sources Url="https://mirror.example.com/kernel/server/" />
</ncproj>
```

A project that writes `<Build Optimize="false" />` still takes the machine `Nullable=false` and the built-in `Configuration=Release`; a project that writes `Configuration="Debug"` wins for that field only.

## Tasks and tools

`Tasks` declared here are global commands. They are listed under `Global tasks` in `pit help` and run from any directory as `pit <name>`; their `$(ProjectDir)` is the directory the command was issued from. A project task of the same name wins, and a name that collides with a built-in tool needs `Override="true"`.

`Tools` declared here are global commands backed by an installed plugin; `pit tool add` writes them. They are listed under `Global tools` in `pit help` and run as `pit <name>`. A project or global task of the same name wins, and a declaration whose name matches a built-in tool stays unreachable. See [Tools and plugins](./pit-tools.md).

## Paths

Relative paths written in the machine config are resolved against the project being built, not against the machine config's directory. A shared `<Deploy>`, `<Server Cache>` or `<Sources Directory>` used by several projects should therefore be absolute.

## Upgrade

`pit upgrade` copies only the machine values that differ from the built-in defaults into the generated `.ncproj`. The first-use file contains every default, but those values are not frozen into each project; a project still follows the machine config and future pit defaults.
