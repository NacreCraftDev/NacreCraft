# PIT overview

PIT (`pit`) is the command line toolchain for NacreCraft mods. It creates projects, restores packages, checks and builds code, inspects assemblies, verifies injection rules, runs the client or server, and hosts plugins that extend the command set.

`pit` is a dotnet tool.

## Install

Install the .NET 10 SDK with the official instructions at <https://dotnet.microsoft.com/download/dotnet/10.0>, then:

```shell
dotnet new install NacreCraft.ModSDK.Template    # the dotnet new pit template
dotnet tool install --global NacreCraft.Pit
dotnet tool install --global NacreCraft.Pit.Mcp  # optional, the MCP server
```

To update, `dotnet new install NacreCraft.ModSDK.Template --force` and `dotnet tool update --global NacreCraft.Pit` (or `NacreCraft.Pit.Mcp`). `pit alias` writes the `mpit` shortcut beside the installed tool; `pit alias --remove` deletes it.

## How a command is resolved

`pit <name>` looks for, in order: a project task, a project declared tool, a global task, a global declared tool, and a built-in tool. A bootstrap config exposes its referenced projects' tasks as `<config>/<task>`. The [Tools and plugins](./pit-tools.md) page covers the declarations, plugin manifests and collision rules.

This precedence is why a project can name a task `build` and keep it independent from the built-in `build`.

## Getting started

```powershell
pit new MyMod                 # create a project in a subdirectory
pit build                     # check, compile and deploy
pit runserver                 # build and run the server
pit help                      # every tool, task and declared command
```

## Documentation map

- [Commands](./pit-commands.md) — every built-in tool and its parameters.
- [Tools and plugins](./pit-tools.md) — project/global tasks, declared tools, plugin manifests and resolution order.
- [Project config](./pit-project.md) — the `.ncproj` file, tasks, tools and bootstrap configs.
- [JavaScript tasks](./pit-scripting.md) — build steps written in JavaScript.
- [Global config](./pit-config.md) — the machine-wide defaults every project inherits.
- [Editor support](./pit-editor.md) — the VS Code extension and the language server behind it.
- [MCP server](./pit-mcp.md) — the toolchain exposed to an MCP client over stdio.

## Diagnostics

Every tool shares the diagnostic options `--error-format human|short|json|xml`, `-A/--allow`, `-W/--warn`, `-D/--deny`, `-F/--forbid` and `--error-count`. `pit explain <code>` describes a code; `pit explain` lists the codes pit documents. See [Error codes](../Error%20Codes/error-codes.md).
