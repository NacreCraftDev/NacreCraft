# PIT Commands

| Command | What it does |
|---|---|
| `init` / `new` | Create a mod project in the current directory or a new subdirectory |
| `template` | Browse and pull mod templates, examples and panels |
| `add` | Declare a package, a reference or an injection rule |
| `restore` | Resolve the declared packages into `Build/packages/` |
| `build` | Diagnose, optionally lint, then build |
| `clean` | Drop the build cache, a named cache, or every cache |
| `runserver` / `runclient` | Build the mod and launch the matching side |
| `asm` | Inspect any .NET assembly |
| `hook` | Check injection rules against the types they name |
| `callgraph` | Inspect the call graph and report call cycles |
| `flow` | Show a class execution order as a structured outline |
| `taint` | Follow untrusted values from a root method to a sink |
| `batch` | Run several tasks in one process |
| `icon` | Write a white background mod icon |
| `tool` | Install, remove and run pit plugins |
| `explain` | Explain a diagnostic code, or list every documented code |
| `upgrade` | Convert a csproj based project to a `.ncproj` one |
| `update` | Check nuget.org and update pit |

`pit help` lists every tool, `pit help <tool>` prints one tool's parameters, and `pit help all` prints every tool's help in one run.

## `init`

Create a NacreCraft mod project in the current directory. The template is embedded in `pit`, so this works without `dotnet new` or a machine-wide template install. With no arguments it asks for the fields; positional arguments fill them in the same order without prompting.

| Parameter | Description |
|---|---|
| `[name]` | Mod name, defaults to the directory name |
| `[id]` | Mod id, derived from the name when omitted |
| `[description]` | Mod description |
| `[authors]` | Comma separated author names |
| `[homepage]` | Homepage url |
| `[sources]` | Source repository url |
| `[license]` | License name |
| `--upgrade` | Convert the created csproj to a `.ncproj` right away, removing the csproj |

## `new`

Create a NacreCraft mod project in a new subdirectory named after the mod. The fields and options are the same as `init`, except that the name is required.

```bash
pit new ExampleMod
```

## `template`

Browse and pull mod templates.

| Parameter | Description |
|---|---|
| `view [pattern]` | List template entries, `?` and `*` work as wildcards |
| `example <api id>` | Pull the example file of an entry into the current directory |
| `gui` | Open the template panel in a window |
| `tui` | Open the terminal panel, grading the api usage of the project |
| `--refresh` | Clear the local cache first and pull everything again |

## `add`

Declare a dependency, a reference or an injection rule. The first three are written back to the `.ncproj`, the rule to the `hooks` array of `ncmod.json`.

| Parameter | Description |
|---|---|
| `nuget <id> [version]` | Add a nuget package, the version takes the same syntax as `dotnet add package` |
| `file <path>` | Add a managed dll as a compile reference, written as a `<File>` under `<References>` |
| `project <path>` | Add another project as a reference, written as a `<Project>` under `<References>` |
| `mod <id> [version]` | Add a mod dependency, not implemented yet |
| `hook <target> <method> <replaceType> <replaceMethod>` | Append a rule to the `hooks` array of `ncmod.json`, replacing a call site with one of this mod's methods |

`file` and `project` take a path relative to the current directory and store it relative to the project root.

The rule takes options for the fields that have a closed vocabulary, and only what was chosen is written down:

| Option | Default |
|---|---|
| `--type <form>` | `CallSite`, one of the injection forms listed under `pit hook` |
| `--patch-mode <mode>` | `ILRewrite`, the other being `RuntimeInject` |
| `--placement <place>` | `Replace`, or `Before` / `After` to keep the anchor and insert around it |
| `--environment <side>` | `both`, or `client` / `server` |
| `--label <text>` | none, used by `Mark` and `Probe` |

A rule for the same target, method, form and patch mode is refused instead of appended, since the loader keys a rule that way and a second copy would never land. Run `pit hook` afterwards to check the rule against the target.

```powershell
pit add hook NacreCraft.Game.Server.DedicatedServer Tick MyMod.Probe OnTick
pit add hook NacreCraft.Game.Server.PlayerList BroadcastSystemMessage MyMod.Probe OnBroadcast --type Mark --label broadcast --environment server
```

## `tool`

Install, remove, list and run pit plugins. A plugin is a class library installed under the tool cache; its public `static int <method>(string[])` entry points become commands, either through a `pitools.json` embedded in the plugin or through a `<Tool>` declaration in a project or global config.

```powershell
pit tool add out/MyPlugin.dll    # install and write the commands pitools.json declares
pit tool list                    # installed plugins
pit pack --out dist              # a declared command
pit tool MyPlugin Build          # run an entry point by hand
pit tool remove MyPlugin         # drop the plugin and its declarations
```

| Parameter | Description |
|---|---|
| `add <dll>` | Install a plugin and write the commands `pitools.json` declares into the machine-wide config. |
| `remove <plugin>` | Remove the plugin and every declaration it wrote. |
| `list` | List installed plugins. |
| `<plugin> <method> [args]` | Run an entry point by hand; arguments are passed through unchanged. |

The full resolution order, manifest schema, entry contract and collision rules are in [Tools and plugins](./pit-tools.md).

## `restore`

Resolve the `<Packages>` declared in the project config and copy their assemblies and build files into the project, under `Build/packages` and `Build/targets`. `build` runs the same step on its own, so this is only needed when the restored files are wanted without a build.

| Parameter | Description |
|---|---|
| `[directory]` | Where to restore, relative to the project root, defaults to `Build/packages` |

## `build`

Diagnose and build the mod project in the current directory. The kernel reference assemblies under `Build/kernel` and the declared packages are laid down first, whatever is already there is kept, and only the missing files are fetched. Referenced projects are built too: one that is itself a mod is copied beside the output, so the mods directory picks it up, and anything else is embedded into the assembly as an embedded dependency. Before compiling, the api usage, C# syntax and injection rules are checked against the same references the runtime uses, so a rule an outdated kernel can no longer satisfy fails the build instead of loading. Then the project is compiled, the build targets the packages ship are run, and the result is deployed.

When the collected output is newer than every source file, the project config and its machine layers, the packages, the kernel references and the embedded resources, and the recorded input-set hash matches the previous build, the build is reported as up to date and both the checks and the compiler are skipped. `--check-only`, `--lint` and `--taint` always run the checks.

The check also validates `ncmod.json` against the manifest contract before anything compiles: a non-empty `id` and `version`, the `entrypoints` phase table, and the `depends`/`provides`/`breaks`/`conflicts` shapes. The contract keys are the same strings the loader reports, so a manifest that would be skipped at startup fails here first. A residual v1 `entry` is reported as a warning; a residual `schemaVersion` is ignored. Duplicate ids are left to the loader, which sees every mod in the folder at once; a single project build cannot.

With `--lint` the Roslynator code quality rules run over the same compilation after the regular checks. They are off by default, hidden editor-only hints are skipped, and the output is capped at 500 diagnostics.

With `--taint` every method parameter is treated as untrusted and followed to a dangerous api, which is reported as `NC0005` together with the call chain, so a value that is only handed to `Marshal` after passing through two helpers no longer looks like a plain api usage.

While it works the build draws one line per stage: the stage counter, a braille spinner, a percentage bar and what the stage is on. A restore names packages, the check names files, the advice pass names the assembly it is reading for a missing using, and the build names the assembly and the package targets. The line is coloured, and the colour drops when `NO_COLOR` is set or the output is redirected. `--plain` prints one line per step instead of redrawing, which is what a log or a CI run wants.

| Parameter | Description |
|---|---|
| `-c`, `--configuration <name>` | Build configuration, defaults to the one in `Config.ncproj` |
| `--no-check` | Skip the api, syntax and injection checks and run `dotnet build` directly |
| `--check-only` | Run the api, syntax and injection checks only, build nothing |
| `--no-manifest` | Skip the `ncmod.json` lookup, treat the current directory as a plain C# project (must contain a csproj). Its assembly, project and package references are resolved through msbuild, restoring it first when needed |
| `--lint` | Run the Roslynator code quality rules in addition to the api and syntax checks |
| `--taint` | Follow untrusted input to dangerous apis after the regular checks |
| `--plain` | Print one progress line per step instead of redrawing a single line, for logs and CI |

## `clean`

In a project this removes its build cache, `Build`, and leaves the downloads alone: the next build lays it down again. Outside a project the only thing there is to remove is the shared download cache, so pit says where it is and how big it is and asks first.

Everything pit keeps for itself lives under the user directory — `%LOCALAPPDATA%\NacreCraft\pit` on Windows, `~/.local/share/NacreCraft/pit` on Linux, `~/Library/Application Support/NacreCraft/pit` on macOS — where `Client/`, `Shared/`, `ClientRuntime/`, `Server/`, `Runtime/`, `Template/`, `packages/` and `Update/` are the caches pit can lay down again, and `Tool/` holds the plugins you installed. Updating or reinstalling pit leaves all of it alone, and every project on the machine reuses the same copy. `PIT_CACHE_ROOT` points all of it somewhere else; the older `NCM_CACHE_ROOT` spelling is still read.

A release is split into three bundles: `Shared/` holds the files the client and the server carry byte for byte, `ClientRuntime/` and `Server/` hold only what differs, and `Runtime/` is the merged folder a launch reads — the shared files first, the side's own linked over them.

| Parameter | Description |
|---|---|
| `[target ...]` | Remove the named caches: `client`, `assets`, `shared`, `server`, `clientruntime`, `runtime`, `template`, `packages`, `update`. The `server` target is the cache pit downloads into, never a local kernel folder given to `<Sources Directory>`, which is the project's own copy. Several may be named, and nothing is asked since it was asked for. Works in and outside a project |
| `--all` | Remove every cache without asking: the client jar, the asset objects, the shared and per-side runtimes, the template files, the packages and the update package. Installed plugins are not cache and are kept, and in a project the build cache goes as well |

## `runserver`

Build the current mod and run the NacreCraft server. The runtime is the shared bundle plus the server half, merged into the cache before the launch. On the first run of a project it downloads the Minecraft client jar from the remote index and passes it to the server as `--jar-path`, so the terrain and asset data land in the run directory.

On an architecture other than x64 or arm64 the launch prints the `NC0006` warning and still starts; the kernel and its native layer are only shipped for those two architectures, so it may fail before the game runs.

| Parameter | Description |
|---|---|
| `--refresh` | Refresh the server cache against the remote index, no `ncmod.json` and no build needed. A project on a local kernel directory has nothing to refresh and is told as much |
| `--no-build` | Skip the compile step and stage the existing `Build/out`; the run fails when that output is missing |
| `[server args]` | Everything after `runserver` is passed to the server unchanged |

## `runclient`

Build the current mod and run the NacreCraft client. It shares the `run` folder with `runserver` and prepares the same staged mods, plus the resources the client jar cannot supply. The client runtime is the shared bundle plus the client half, so it carries the client program itself and only downloads what differs from the server.

On an architecture other than x64 or arm64 the launch prints the `NC0006` warning and still starts; the kernel and its native layer are only shipped for those two architectures, so it may fail before the game runs.

The vanilla jar carries no `pack.mcmeta`, only the `en_us` language table and none of the sounds, so the rest comes from the resource index the launcher downloads alongside the version. Those objects are kept once per machine under the user cache and shared by every project, and only the missing ones are fetched:

- `--assetsDir` points at that shared directory, whose `indexes` and `objects` hold the content addressed files
- `--assetIndex` names the index the kernel lands from, which is where the language tables, the fonts and `pack.mcmeta` come from
- `--sounds-dir` hands over a plain copy of the sound entries, since the kernel reads audio from a directory rather than from the object store

On the first run of a project the Minecraft client jar is downloaded too and passed as `--jar-path`; afterwards the extracted assets stay in `run`.

| Parameter | Description |
|---|---|
| `--refresh` | Refresh the kernel cache against the remote index, no `ncmod.json` and no build needed |
| `--no-build` | Skip the compile step and stage the existing `Build/out`; the run fails when that output is missing |
| `[client args]` | Everything after `runclient` is passed to the client unchanged |

## `asm`

Inspect a .NET assembly: type list, type details, decompiled source, dependencies, embedded resources. A resource can also be taken out, and a file embedded into an assembly.

| Parameter | Description |
|---|---|
| `<assembly>` | Path to a .NET assembly |
| `-t`, `--type <name>` | Show type details |
| `-d`, `--decompile <name>` | Decompile a type to C# source |
| `-dep`, `--dependencies` | List assembly dependencies |
| `-res`, `--resources [name]` | List the embedded and linked resources, or extract one when a name is given |
| `-ar`, `--add-resource <file>` | Embed a file into the target assembly as a resource, repeatable |
| `-rr`, `--remove-resource <name>` | Remove a resource from the target assembly, repeatable |
| `-r`, `--reference <dir>` | Extra directory to look for dependencies, repeatable |
| `-o`, `--output <file>` | Write to a file: the text output, or the extracted resource |

A type may be named by its short name, its full name, or its nested form. Nested types resolve as `Namespace.Outer.Inner`, `Namespace.Outer+Inner` or `Namespace.Outer/Inner`, and a name without its namespace resolves when the trailing part is unique.

A resource name may be shortened to a unique trailing part. Extraction without `-o` lands in the current directory under the resource name.

`-ar` names the resource after the file, which is how the loader matches an embedded dependency, and `ncmod.json` is the mod declaration it recognizes a mod by. A name the target already carries is replaced, so pointing at an existing resource is also how a replacement is done. Embedding rewrites the assembly, which drops a strong name signature.

`-rr` takes a resource back out, matched by full name or a unique trailing part. Every name is resolved before the file is rewritten, so a name that matches nothing leaves the assembly untouched. Removing works the same way as embedding and also drops a strong name signature.

```powershell
pit asm Build/kernel/NacreCraft.Game.dll -res NacreCraftGame.World.Level.Block.blocks.txt -o blocks.txt
pit asm Build/kernel/NacreCraft.Game.dll -res blocks.txt      # same resource, into the current directory
pit asm Build/out/MyMod.dll -ar Build/packages/MyLib.dll      # embed a dependency into a built mod
pit asm Build/out/MyMod.dll -rr MyLib.dll                     # drop it again
```

## `callgraph`

Scan the project sources and print the call graph: the entry methods, the conditional branches, the call ends, and the cycles that never leave. The graph is built from the same Roslyn compilation the checks use, so it follows the ncproj exclusions and references.

| Parameter | Description |
|---|---|
| `-p`, `--project <dir>` | Project directory to inspect, defaults to the current directory or its nearest `.ncproj` parent |
| `-r`, `--root <method>` | Start from this method instead of the detected entries, repeatable |
| `--no-ncproj` | Ignore the ncproj config, scan every source file and allow a plain directory |
| `--exclude <pattern>` | Skip source paths matching this pattern, repeatable, combined with the ncproj `Exclude` |
| `--depth <n>` | Limit the call depth, `0` means no limit |
| `--no-external` | Hide calls that leave the project sources |
| `--no-cycles` | Skip the call cycle section |
| `--no-color` | Disable ANSI colours in the console |
| `-o`, `--output <file>` | Write the report to a file instead of the console |

An entry is a method with no incoming call, `Main` first. Private and file-local methods, abstract or extern declarations and compiler generated members are left out, since nothing calls them and they are not the top of the graph. A conditional call carries its test as `[if ...]`, `[else]`, `[&&]` or `[?.]`; a call back into a method still being expanded is `[recursive]`, a call outside the sources is `[external]`, and a branch cut by `--depth` is `[depth]`. Calls to the same target under one caller are merged with `xN`, and a body is expanded once per report so later references say `[expanded]`.

The cycle section lists the calls that have no exit and whose condition never flips. A walk is capped at 256 levels and 20000 nodes, which keeps a very wide graph bounded.

```powershell
pit callgraph --no-external
pit callgraph -r MyMod.Entry.OnLoad --depth 3
pit callgraph -o callgraph.txt
```

## `flow`

Show the execution order of a class as a tree, without reading the C#. Each method's statements are listed in order, with branches, loops, `try`/`catch`, `using`, `lock` and local functions nested below the step that owns them. The outline is built from the same Roslyn operations the call graph uses.

| Parameter | Description |
|---|---|
| `-p`, `--project <dir>` | Project directory to inspect, defaults to the current directory |
| `-f`, `--file <path>` | Source file to inspect, repeatable, defaults to every project source |
| `-c`, `--class <name>` | Class to show, defaults to every class in the selected files |
| `--no-ncproj` | Ignore the ncproj config, scan every source file and allow a plain directory |
| `--exclude <pattern>` | Skip source paths matching this pattern, repeatable |
| `--depth <n>` | Limit nested statement depth, `0` means no limit |
| `--all` | Expand every class body, not only the class named with `--class` |
| `--no-color` | Disable ANSI colours in the console |
| `-o`, `--output <file>` | Write the outline to a file instead of the console |

Without `--class` the command lists the classes and their method signatures; naming a class expands its method bodies. A path ending in `.cs` is taken as a file, so `pit flow Main/Site/AccountAdminEndpoints.cs` and `pit flow AccountAdminEndpoints` both work. Steps use the same tree branches as the call graph: `├─` when another step follows, `└─` for the last one, and nested blocks carry `│` under their parent.

```powershell
pit flow AccountAdminEndpoints
pit flow -f Main/Site/AccountAdminEndpoints.cs
pit flow --all -o flow.txt
```

## `taint`

Follow untrusted values from a root method to a sink and print every route that carries one there. The walk uses the same Roslyn operation tree as the call graph, so it follows a value through locals, assignments, fields, properties, arguments and local calls — which is what a text search over the sources cannot do.

| Parameter | Description |
|---|---|
| `-p`, `--project <dir>` | Project directory to inspect, defaults to the current directory |
| `-f`, `--file <path>` | Source file to inspect, repeatable, defaults to every project source |
| `-c`, `--class <name>` | Class to inspect, repeatable |
| `-m`, `--method <name>` | Method to inspect, repeatable |
| `--no-ncproj` | Ignore the ncproj config, scan every source file and allow a plain directory |
| `--exclude <pattern>` | Skip source paths matching this pattern, repeatable |
| `-r`, `--root <method>` | Root method whose parameters are untrusted, repeatable, defaults to every method in scope |
| `--root-parameter <name>` | Only treat this parameter of a root as untrusted, repeatable; every parameter is seeded when omitted |
| `--source <pattern>` | Treat a matching method as a source: what it returns is untrusted, repeatable |
| `--sink <pattern>` | Treat a matching method as a sink, repeatable |
| `--sanitizer <pattern>` | Treat a matching method as a sanitizer: what it returns is clean, repeatable |
| `--rules <file>` | Json file with `sources`, `sinks` and `sanitizers` arrays |
| `--depth <n>` | Interprocedural depth, defaults to `8`, `0` means the internal limit |
| `--interprocedural <mode>` | `none` or `summary`, defaults to `summary` |
| `--no-fields` | Do not follow fields and properties |
| `--no-external` | Stop propagation at the project boundary instead of following calls out of it |
| `--max-paths <n>` | Stop after this many paths, defaults to `200` |
| `--no-color` | Disable ANSI colours in the console |
| `-o`, `--output <file>` | Write the report to a file instead of the console |

A pattern matches a method by full name, by type and method name, or by method name alone, with `*` and `?` as wildcards; `System.IO.File.*` therefore covers every `File` overload. The dangerous apis the taint check already knows are sinks on their own, so `--sink` is for the calls this project considers dangerous rather than for repeating them.

The usual text escapes are sanitizers by default — `Uri.EscapeDataString`, `WebUtility.HtmlEncode`/`UrlEncode`, `HttpUtility` and `Regex.Escape` — and they are checked before the configured rules, so a broad sink pattern does not turn an escape call into a finding.

Every parameter of a root is seeded by index, so a value handed to the second parameter is not mistaken for the first; `--root-parameter` narrows that to the names given, which is how a call whose other arguments are trusted is checked. A `summary` run follows local calls and stops on a cycle; `none` stays inside the root. Each report entry is the call chain and the sink site, and the same chain at the same position is reported once. A run that never met a sink says `no sink matched`, which is how it differs from a run that met sinks but found no route.

```powershell
pit taint -r MyMod.Entry.OnLoad --sink "System.IO.File.*" --sanitizer "System.Net.WebUtility.HtmlEncode"
pit taint --rules taint.json --interprocedural none -o taint.txt
pit taint -c MyMod.Net.Handler --no-fields
```

`build --taint` runs the same analysis over every source and reports `NC0005`, and `hook` runs it over each replacement method, since a replacement receives whatever the original received.

Fields and properties are tracked per object, not per symbol: every `new` gets a slot that stays the same across calls, so a field written on one instance does not mark another, and an object handed to a method carries what was written into it. A slot whose constructor took untrusted arguments counts as untrusted as a whole, since that state cannot be read back. Static fields belong to no instance and are shared by the run.

Collection elements are followed loosely, the way CodeQL models element content without the index: a write method (`Add`, `Insert`, `Append`, `Write`, `Set`, `Enqueue`, `Push` and the like) marks its receiver when an argument is untrusted, and reading anything back out of that receiver — an indexer, `foreach`, `ToString` — counts as untrusted. Writing one element therefore marks the whole collection.

A call through an interface or a virtual method is resolved to what can actually run there. The receiver type is known when the object came from a `new` in the same walk, which narrows the call to the one implementation; when it is unknown, every implementation in the sources is followed and their results are merged. A contract with more than 8 implementations, or a method declared on `object`, falls back to the declaration so a wide interface cannot explode the walk.

## `batch`

Run several tasks in one process. Each task is a complete command line without the `pit` prefix, and `&` separates them. The project and the global config are loaded once, so repeated checks do not pay the startup cost again while every task still starts from a clean state.

| Parameter | Description |
|---|---|
| `--continue-on-error` | Keep going after a task fails instead of stopping |

An `&` inside double or single quotes belongs to the argument rather than separating tasks, and `\&` escapes one outside quotes. A task that exits non-zero stops the run with that code; with `--continue-on-error` the remaining tasks still run and the first failure is returned at the end.

```powershell
pit batch 'taint -r MyMod.Entry.OnLoad --sink "System.IO.File.*"&callgraph --no-external'
pit batch --continue-on-error 'build --check-only&hook'
```

## `hook`

Check the injection rules of a mod before the server ever loads them: every `hooks` or `mixins` entry in `ncmod.json` and every `[Inject]` / `[Mixin]` annotation in the sources. The C# syntax check runs first, since a rule cannot be read out of sources that do not compile. The manifest contract is validated before either, so a malformed manifest is reported before the rules are read.

| Parameter | Description |
|---|---|
| `--project <dir>` | Check the project in that directory instead of the current one |

What it verifies: the hook type, patch mode, placement and environment are known spellings, the target type and method exist among the kernel assemblies and the referenced projects, the replacement class and method exist in this project, and the replacement signature can carry what the form hands it. A `CallSite` or `MethodBody` replacement takes the target's parameters, with its receiver first for an instance method; `Mark` is called as `void M(string label)`; `LocalRead` and `Constant` take nothing; `LocalWrite` takes the written value; `CallArg` takes the host parameters and the original value. Anchors a form cannot work without are required as well: `LocalIndex` for `LocalRead`/`LocalWrite`, `ConstantValue` for `Constant`, `ArgumentIndex` for `CallArg`.

A rule written as an annotation cannot exist in a project that sets `DependsOnModApi="false"`, since the annotation type comes from the mod api; that combination is reported on its own rather than left to surface as a missing type.

Rules whose `patchMode` is `RuntimeInject` are counted and left alone, since that route has its own limits.

The manifest is read with a reader that keeps line and column on every token, so a report points at the entry that is wrong rather than at the file as a whole: a manifest that is not valid json is reported where it broke (with the usual cause spelled out), and each rule is checked for fields that are not part of the rule table and for values of the wrong kind.

New rules are appended with [`pit add hook`](#add), and a rule that the loader would refuse for the same key is not written a second time.

```powershell
pit hook                        # check the project in the current directory
pit hook --project ../OtherMod  # check another one
```

## `explain`

Print the meaning of one diagnostic code, the counterpart of `rustc --explain`. Without an argument it lists every code this pit documents. A code pit does not document is answered with where it comes from: a `CS` code points at the Microsoft compiler-message reference.

| Parameter | Description |
|---|---|
| `[code]` | Code such as `NCP001` or `NCH`; leave it out to list every documented code |

## `icon`

Generate a white background mod icon with the mod name.

| Parameter | Description |
|---|---|
| `-f`, `--force` | Overwrite an existing icon without asking |

## `upgrade`

Convert a csproj based mod project to a `.ncproj` one. What pit does not understand is listed so it can be handled by hand; the original csproj is renamed to `.bak` unless `--no-backup` is given.

| Parameter | Description |
|---|---|
| `[file]` | The csproj to convert, defaults to the only csproj in the current directory |
| `--no-backup` | Delete the original csproj instead of keeping a `.bak` copy |

## `update`

Check nuget.org and update pit to the latest version. A newer package is downloaded into `Update/` first, then a script there runs `dotnet tool update` against that local copy, so the install itself does not depend on nuget.org being reachable. Takes no parameters.

## Diagnostics

Checks print rustc-style diagnostics: a message, the file and position, the source line with a caret and a label, notes and suggestions. The block is not one fixed template — a diagnostic may carry a secondary span drawn with `---` beside the primary caret (an expected type), a label placed under the source with a `|` connector, a `note:` with its own arrow and snippet (a declaration site), a suggestion on another line, or an insertion shown with `+` under the text to add. A span that crosses lines is drawn as a block: a `|` rail down every covered line, `____` opening and `|____^` closing brackets, and `... |` when a long span elides its middle. A suggestion that replaces several lines is printed as the old lines marked `-` and the new lines marked `+`.

Notes may carry several lines, and the continuation aligns under the first line's text. A warning produced by an analyzer also names the rule's category and whether it is on by default. After the diagnostics come `warning: N warnings emitted`, the pluralised `error: aborting due to N previous errors`, and, when pit documents the code, a `pit explain <code>` footer.

| Option | Description |
|---|---|
| `--error-format human\|short\|json\|xml` | `human` (the default) prints the snippet block, `short` one `file:line:column: error[code]: message` line, and `json`/`xml` one document for the whole run on the standard error. The machine documents carry the rendered text of each diagnostic in a `rendered` field |
| `-A, --allow <code>` | Drop that diagnostic; several codes may be comma separated |
| `-W, --warn <code>` | Report it as a warning |
| `-D, --deny <code>` | Report it as an error, so the build stops |
| `-F, --forbid <code>` | Report it as an error, and a later `--allow` or `--warn` cannot lower it again |
| `--error-count <n>` | Stop after `n` errors and say how many were suppressed; `0` (the default) keeps every one |

When the same code, the same message and the same advice occur at several sites, they fold under one header with a site count, so the message and help are printed once. Cascading diagnostics that only repeat a root cause already reported are dropped. Every diagnostic carries a stable code, and `pit explain <code>` prints what it means; `pit explain` without a code lists the codes this pit documents. The codes pit defines are `NCP001` to `NCP008` for the project config, `NCH` for injection rules, `NC0001`, `NC0002`, `NC0005` and `NC0006` for the api, taint and platform checks, and the shared `manifest.*` keys for the v2 mod manifest; compiler and analyzer codes such as `CS0103` pass through unchanged.

