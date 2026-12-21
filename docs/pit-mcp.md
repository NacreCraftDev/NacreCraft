# PIT MCP server

`pit-mcp` is a stdio [Model Context Protocol](https://modelcontextprotocol.io) server that exposes the pit toolchain to an MCP client. It ships as its own dotnet tool and runs the installed `pit` CLI as a child process for every request, so `pit` has to be installed as well.

## Install

Install `pit` first as described in [PIT](./pit.md#install), then install or update the server:

```shell
dotnet tool install -g NacreCraft.Pit.Mcp
dotnet tool update -g NacreCraft.Pit.Mcp
```

## Client configuration

A client launches the server with no arguments; the workspace it starts in is the default project directory.

```json
{
  "mcpServers": {
    "nacrecraft-pit": {
      "command": "pit-mcp"
    }
  }
}
```

## Tools

Every tool maps to a pit command. The call runs in the project directory given by `projectDir`, or in the server working directory when it is left out.

| Tool | Command | Notes |
|---|---|---|
| `pit_help` | `pit help [tool]` | Full list or one command's arguments |
| `pit_explain` | `pit explain <code>` | Diagnostic code reference |
| `pit_new` | `pit new` | Create a mod project in a new directory |
| `pit_init` | `pit init` | Initialize the current directory |
| `pit_add` | `pit add` | Nuget, file, project and hook rules |
| `pit_restore` | `pit restore` | Resolve the declared packages |
| `pit_build` | `pit build` | Diagnose, build and deploy |
| `pit_hook` | `pit hook` | Check the injection rules |
| `pit_callgraph` | `pit callgraph` | Call graph and unreachable cycles |
| `pit_flow` | `pit flow` | Execution order of a class |
| `pit_taint` | `pit taint` | Untrusted values into dangerous sinks |
| `pit_asm` | `pit asm` | Inspect or rewrite an assembly |
| `pit_template` | `pit template view\|example` | Browse the catalog or pull an example |
| `pit_clean` | `pit clean` | Remove build and download caches |
| `pit_batch` | `pit batch` | Several commands in one run |
| `pit_upgrade` | `pit upgrade` | Convert a csproj to a `.ncproj` |
| `pit_icon` | `pit icon` | Write a white background icon |
| `pit_tool` | `pit tool` | Manage and run plugins |
| `pit_alias` | `pit alias` | Write or remove the `mpit` shortcut |
| `pit_update` | `pit update` | Update pit itself |
| `pit_run` | `pit <command>` | Escape hatch for project tasks and other commands |

`runserver`, `runclient`, `template gui` and `template tui` are not available: they need a terminal or keep running until stopped. `pit_run` refuses them as well.

## Settings

| Variable | Meaning |
|---|---|
| `PIT_PATH` | The pit executable to call, `pit` from PATH by default |
| `PIT_MCP_READONLY=1` | Register only the tools without a side effect |
| `PIT_MCP_TIMEOUT_SECONDS` | Default timeout of one call, 900 by default |
| `PIT_MCP_MAX_OUTPUT` | Characters kept from one stream, 256K by default |
| `PIT_MCP_ERROR_FORMAT` | Diagnostic shape, `short` by default |

## Behaviour

- Every result carries the command line, the exit code, stdout and stderr, both as text and as structured content. A non-zero exit marks the result as an error.
- Each call is a child process with stdin closed, so a command that would prompt reads an end of input instead of waiting on the protocol stream. Tools that need a confirmation refuse the call unless the parameter says otherwise, for example `pit_icon` requires `force=true`.
- Calls in the same project directory run one at a time; different projects may run in parallel.
- Output over the limit keeps the head and the tail, which is where a diagnostic and its summary sit.
- A timeout or a client cancellation stops the whole process tree.
- Tools are annotated for MCP clients: read-only and destructive tools are marked, and `PIT_MCP_READONLY=1` removes every tool that writes.

## Diagnostics

`pit-mcp --list-tools` prints the tool catalog as JSON without opening the protocol stream, respecting `PIT_MCP_READONLY`. `pit-mcp --self-check` reports the pit executable it finds, the working directory and the settings, then runs `pit help`.
