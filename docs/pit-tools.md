# PIT tools and plugins

`pit` resolves a command name through several layers before it reports the name as unknown. Understanding that order is what makes project tasks, machine-wide tasks and plugins predictable.

## Resolution order

For `pit <name>`:

1. A task declared in the project `.ncproj`.
2. A tool declared in the project `.ncproj` (`<Tools><Tool .../></Tools>`).
3. A task declared in the machine-wide `Config.ncproj`.
4. A tool declared in the machine-wide `Config.ncproj`.
5. A built-in tool (`build`, `hook`, `asm`, …).

A bootstrap config exposes the tasks of its referenced projects as `<config>/<task>`; those are matched before the plain project tasks.

If nothing matches, pit prints the unknown name, suggests the closest known command, and offers to run it when the input is interactive. The subcommand is repaired the same way (`pit bould` suggests `build`), and a repaired command is confirmed before it runs.

## Tasks and tools are different

| Kind | Declared in | Runs | Arguments |
| --- | --- | --- | --- |
| Task | `<Tasks><Task ...>` | A sequence of `Exec`, `Copy`, `Zip`, `Tool` and `Script` steps | Task arguments are not supported yet; extra arguments are reported and ignored |
| Tool | `<Tools><Tool ...>` | One public static plugin entry point | The command line after the name is passed through unchanged |

A task is orchestration inside pit. A tool is an extension: the code lives in an installed plugin assembly and pit only supplies the dispatch.

## Declaring a tool

A project or the machine-wide config can declare a command:

```xml
<Tools>
  <Tool Name="pack"
        Plugin="MyPlugin"
        Type="MyPlugin.Packer"
        Method="Pack"
        Description="pack the build output" />
</Tools>
```

| Attribute | Meaning |
| --- | --- |
| `Name` | The command word, run as `pit <name>`. It cannot start with `-` and cannot contain whitespace, `/`, `\` or `:`. |
| `Plugin` | The installed plugin folder and assembly name under the tool cache. |
| `Type` | The type carrying the entry point. It may be a full name or a name resolved by the plugin convention. |
| `Method` | The entry point name. |
| `Description` | Shown by `pit help`. Optional. |

A project tool runs whenever that project is the current one. A global tool runs from any directory. A task of the same name wins; a tool whose name equals a built-in tool is unreachable and reported by `pit help`.

## Installing a plugin

A plugin is a class library. `pit tool add <dll>` copies **every dll beside the given one** into the tool cache under the dll's own name, so a plugin that ships its own dependencies still loads. Installing the same name twice overwrites the folder.

The plugin can embed a `pitools.json` that declares the commands it provides:

```json
{
  "schemaVersion": 1,
  "tools": [
    {
      "name": "pack",
      "type": "MyPlugin.Packer",
      "method": "Pack",
      "description": "pack the build output"
    }
  ]
}
```

`pit tool add` reads that manifest with metadata only, before copying anything:

- `schemaVersion` must be `1`;
- `tools` must be a non-empty array;
- every entry needs a non-empty `name`, `type` and `method`;
- names must be command words and unique within the plugin;
- every declared entry point is validated against the assembly;
- the name must not collide with a built-in tool, a global task or another plugin declaration.

Only after those checks pass are the dlls copied and one `<Tool>` entry per command written into the machine-wide `Config.ncproj`. A manifest that is present but invalid refuses the install.

Without `pitools.json`, the plugin is installed but adds no command; run it by hand with `pit tool <plugin> <method> [args]`.

## Plugin entry contract

An entry point is:

```csharp
public static int Pack(string[] args)
```

- public and static;
- returns `int`, which becomes pit's exit code;
- takes exactly one `string[]`, which is the command line after the command name.

The type is chosen by the declared `Type` if one is given. For the legacy `pit tool <plugin> <method>` form, the type must carry the plugin name as its simple name or full name, so `MyPlugin.Tools.dll` can stand for the class `Tools` in namespace `MyPlugin`.

A wrong type, a wrong method or an overloaded method is reported with the available names; a method with the wrong signature is not treated as an entry point at all.

## Managing plugins

| Command | Effect |
| --- | --- |
| `pit tool add <dll>` | Install the plugin, validate `pitools.json`, and write its declared commands. |
| `pit tool remove <plugin>` | Delete the plugin folder and every `<Tool>` declaration it wrote. |
| `pit tool list` | List the installed plugins, one per line. |
| `pit tool <plugin> <method> [args]` | Run an entry point by hand; everything after the method is passed through unchanged. |

`add`, `remove` and `list` are reserved subcommands, so a plugin cannot use those names.

The tool cache is under `Tool/` in the pit user directory (`%LOCALAPPDATA%\NacreCraft\pit` on Windows, `~/.local/share/NacreCraft/pit` on Linux, `~/Library/Application Support/NacreCraft/pit` on macOS). `PIT_CACHE_ROOT` moves the whole cache; `NCM_CACHE_ROOT` is the legacy spelling and is still read.

## What a plugin can reach

Plugins run inside the pit process. They can read and write files, start processes and call any API pit can call. There is no sandbox. A plugin that calls `Environment.Exit` takes pit down with it.

Declared entries are validated at install time; an entry called through the legacy `<plugin> <method>` form is validated only when it is invoked. Only install plugins you trust.

## Adding dependencies versus adding tools

`pit add` edits the project, not the tool cache:

- `pit add nuget`, `file` and `project` write compile references into `.ncproj`;
- `pit add hook` writes an injection rule into `ncmod.json`;
- `pit add mod` is reserved for the mod repository and is not implemented yet.

There is no `pit add tool`. Tool installation is `pit tool add`.

## Diagnostics

- `pit help` lists built-in tools, project tasks, global tasks, project tools and global tools with their descriptions.
- `pit help <name>` prints the parameters or usage of a built-in or declared command.
- A declared tool that shadows a built-in is unreachable; `pit help` names it so the collision is visible.
- A plugin that throws reports the exception message and returns exit code 1; the pit process continues.

See [Commands](./pit-commands.md) for the built-in surface and [Project config](./pit-project.md#tasks-and-tools) for the XML that declares tasks and tools.
