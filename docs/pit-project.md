# PIT Project Config

A mod project can carry a `.ncproj` file next to `ncmod.json`. It holds development-time settings only — how the project is built, run and packaged — and is never embedded into the mod, unlike `ncmod.json`, which the loader reads at runtime.

Everything this file omits comes from the configuration layers around it: the nearest `Directory.NcProject.yml` for `Check`/`Build`, then the machine `Config.ncproj`, then the built-in `Config.ncproj`. Scalars merge field by field; a collection the project declares replaces the inherited one. See [Global config](./pit-config.md) for the precedence and the built-in values.

With a `.ncproj` present pit compiles the project with Roslyn directly; without one it falls back to `dotnet build`. Tasks declared here run as `pit <task>`.

Everything the build needs at build time lives under `Build`: `Build/kernel` holds the NC reference assemblies synced from the kernel cache, or from the local kernel directory when `<Sources>` names one, `Build/packages` the packages pulled by the restore, `Build/targets` the props and targets those packages ship, `Build/obj` the intermediate directory the build targets run in, and `Build/out` the build output.

```xml
<ncproj version="1">
  <Check LangVersion="latest" />
  <Build AssemblyName="Demo" Configuration="Release" Output="Build/out" OutputType="Library"
         RootNamespace="Demo" Nullable="true" ImplicitUsings="true" DefineConstants="DEBUG" ExtraArgs=""
         SharedDependencies="true">
    <!-- a package the kernel already ships is not embedded again; these names never are -->
    <NoEmbed Include="NativeLib.dll" />
  </Build>
  <Packages>
    <Package Id="Newtonsoft.Json" Version="13.0.3" />
  </Packages>
  <References>
    <File Include="libs/**.dll" />
    <Project Include="../SharedLib" />
  </References>
  <Server Cache="cache" Args="--nogui" Debug="false" />
  <Client Version="26.2" Jar="https://example.com/client.jar" Args="--username dev" />
  <!-- Directory names a local kernel folder and stands in for the download cache, Url is used when it is not there -->
  <!-- Url points at the server folder; shared and client are taken from the sibling folders of the same name -->
  <Sources Url="https://example.com/kernel/" Index="index.txt" Format="sha256-lines" />
  <Template Url="https://example.com/NacreCraftTemplate.yaml" Base="https://example.com/NacreCraftTemplate" />
  <InternalsVisibleTo>
    <Assembly Name="MyMod.Tests" />
  </InternalsVisibleTo>
  <AvaloniaResources>
    <Resource Include="Gui/Assets/**" />
  </AvaloniaResources>
  <EmbeddedResources>
    <Resource Include="assets/**" />
    <Resource Include="Fonts/icon.ttf" LogicalName="icon.ttf" />
  </EmbeddedResources>
  <Deploy To="run/mods;../host/mods" />
  <!-- kept out of the compile source list, the checks and the axaml pick up -->
  <Exclude Include="legacy/**;third_party/**" />
  <Tasks>
    <Task Name="release" Description="build and pack" Depends="check">
      <Exec>pit build</Exec>
      <Copy From="Build/*.dll" To="dist/" />
      <Zip From="dist" To="dist/$(ModId)-$(ModVersion).zip" />
      <!-- optional, only for a plugin installed with 'pit tool add' -->
      <Tool Name="MyPlugin" Method="Pack" Args="--out dist" />
    </Task>
  </Tasks>
</ncproj>
```

| Element | Attributes |
|---|---|
| `Check` | `LangVersion` — the C# version used for the api and syntax checks |
| `Build` | `AssemblyName`, `Configuration`, `Output`, `OutputType` — `Library` (the built-in default) or `Exe`, a plain compilation choice, pit writes neither an apphost nor a runtimeconfig, `RootNamespace` — used as the default prefix of embedded resource names, `Nullable`, `ImplicitUsings`, `DefineConstants`, `ExtraArgs`, `DependsOnModApi` — whether the mod api is restored as a compile reference and staged next to the mod, `true` in the built-in defaults; set it to `false` for a pure mod that does not use the api, `AllowUnsafe` — the equivalent of the csproj `AllowUnsafeBlocks`, `false` in the built-in defaults; a mod that turns it on also has its `unsafe` code measured by the memory safety check, `SharedDependencies` — whether a package assembly the kernel already ships is left out of the mod, `true` in the built-in defaults; a mod that must carry its own copy sets it to `false`. The `NoEmbed` children name assemblies that are never embedded, as complete file names, a semicolon separated list in `Include` |
| `Packages` | one `Package` per dependency with `Id` and an optional `Version`, the version range syntax matches NuGet |
| `References` | `File` — a dll path or pattern, `*`, `?` and `**` work as wildcards, used as a compile reference only; `Project` — the directory or the project file of another project, ncproj or csproj, built first so its output is up to date, then what it produced is copied beside the built assembly when it is itself a mod, and embedded into the assembly as an embedded dependency when it is not. Both paths are resolved relative to the project root |
| `Server` | `Cache` — where the runtime files are cached, the shared download cache in the built-in defaults, `Args` — extra server arguments, `Debug` — always run in debug mode |
| `Client` | `Version` — the client jar to fetch, `Jar` — a direct download url instead of the version manifest, `Args` — extra client arguments |
| `Sources` | `Directory` — a local kernel folder resolved against the project root, taking the place of the cache: the build and `runserver` both read the kernel from there, and it is synced again on every build so an edited kernel shows up at once. A server build output works as it stands, the assemblies in its `kernel` subfolder being read along with the ones beside it; a folder that is not there falls back to `Url` with a warning. `Url` — where the kernel is fetched from, used as it stands so a mirror prefix can be glued in front; the built-in default is the official release server folder, `Index` — the manifest file name, `index.txt` by default, `Format` — `sha256-lines` (the default), `plain` or `regex`, `Pattern` — the two capture groups, hash then path, of the regex form. A partial element overrides only the fields it writes. |
| `Template` | `Url` — where the template catalog is fetched from, `Base` — the base the example files are pulled from, replacing the one written in the catalog; either may be left out, and both take a mirror prefix the same way `Sources` does |
| `InternalsVisibleTo` | one `Assembly` per friend assembly with `Name`, emitted as `[assembly: InternalsVisibleTo]` |
| `AvaloniaResources` | one `Resource` per pattern with `Include`, packed into the `!AvaloniaResources` resource the Avalonia asset loader reads; every `*.axaml` of the project is picked up as well, so only plain assets have to be listed |
| `EmbeddedResources` | one `Resource` per pattern with `Include` and an optional `LogicalName`; every matched file is embedded into the built assembly. Without `LogicalName` the resource name is the root namespace plus the file path relative to the project root, slashes turned into dots, so files outside the project root need an explicit one |
| `Deploy` | `To` — semicolon separated directories the built dll is copied into right after a successful build |
| `Exclude` | `Include` — semicolon separated patterns kept out of everything pit scans on its own: the compile source list, the api and syntax checks and the axaml pick up. Patterns are relative to the project root, `*` and `?` stay within one segment and `**` crosses directories. A pattern without a wildcard also covers everything under it, one with a wildcard has to match the whole path — see [Exclude patterns](#exclude-patterns). Patterns declared elsewhere, such as `<References>` or `<AvaloniaResources>`, are still honored as written, so an excluded directory can still be referenced on purpose |
| `Tasks` | one `Task` per task with `Name`, `Description`, `Depends` and `Override`, holding `Exec` steps that run a command line, `Copy` steps that take `From` and `To`, `Zip` steps that pack the `From` directory into the `To` file, and `Tool` steps that take `Name`, `Method` and `Args` and call an installed plugin in this process, and `Script` steps that run JavaScript written inline or named through `File`. `$(Configuration)`, `$(ProjectDir)`, `$(ModId)`, `$(ModName)`, `$(ModVersion)` and `$(env:NAME)` are substituted in every attribute |
| `Tools` | one `Tool` per declared command with `Name`, `Plugin`, `Type`, `Method` and an optional `Description`; the command runs as `pit <name>` and the command line is passed to the entry point. The machine wide config is what `pit tool add` writes, and a project config may declare its own; see [Tools and plugins](./pit-tools.md) |
| root | `Override` — the default for tasks that do not carry their own; `Bootstrap` — `true` marks a config that aggregates other projects instead of holding sources |

## Bootstrap configs

A workspace may hold several unrelated mods. Point the workspace at one `.ncproj` with `Bootstrap="true"`; it carries no sources and needs no `ncmod.json`, and the projects it references with the usual `<References><Project .../></References>` become its workspace.

- `pit` lists their tasks as `<config>/<task>`, where `<config>` is the config file name without `.ncproj`, and runs them in the owning project. A task declared on the bootstrap itself keeps its plain name.
- The language server loads the referenced projects through the same config; see [Editor support](./pit-editor.md).
- A bootstrap cannot reference another bootstrap, and the error names both files.

```xml
<ncproj version="1" Bootstrap="true">
  <References>
    <Project Include="Mods/First" />
    <Project Include="Mods/Second" />
  </References>
</ncproj>
```

## Exclude patterns

A pattern is relative to the project root and is matched against whole paths. Without a wildcard it also covers everything under the named directory; with a wildcard it does not, so a directory whose name needs one has to be written with `/**` after it. Several `<Exclude>` elements add up.

```xml
<Exclude Include="legacy" />      <!-- the directory legacy and everything under it -->
<Exclude Include="legacy/**" />   <!-- the same thing -->
<Exclude Include="_rev*" />       <!-- only a root entry named _rev... , never a directory's contents -->
<Exclude Include="_rev*/**" />    <!-- every directory whose name matches, and everything under it -->
<Exclude Include="_rev**" />      <!-- anything whose path starts with _rev, files and directories alike -->
```
