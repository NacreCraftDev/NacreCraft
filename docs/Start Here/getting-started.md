# Build from source

This page is for a development checkout. To install a prebuilt release instead, see [Installation](./install.md).

## Requirements

- .NET 10 SDK
- Windows, Linux or macOS

## Get the code

```bash
git clone https://github.com/NacreCraftDev/NacreCraft.git
cd NacreCraft
```

## Build the server

```bash
dotnet build NacreCraft.ServerStart/NacreCraft.ServerStart.csproj -c Release
```

## Build the client

```bash
dotnet build NacreCraft.ClientStart/NacreCraft.ClientStart.csproj -c Release
```

Both entry points initialize the embedded assembly loader first, run the mod bootstrap, and only then resolve server or client types. Passing `--debug` raises the log level to debug and enables the detailed log format.

## Run

```bash
dotnet run --project NacreCraft.ServerStart -c Release
dotnet run --project NacreCraft.ClientStart -c Release
```

The first server start creates the runtime directory, extracts the language files, prepares the asset cache and creates the world save. Ports and world settings come from the configuration file and the startup log.

## Mod toolchain

Mods are built with `pit`, the CLI from the [NacreCraft.ModSDK](https://github.com/NacreCraftDev/NacreCraft.ModSDK) repository. It compiles `.ncproj` projects, resolves packages and references, runs checks, and produces the mod layout the loader expects. The repository also ships the `dotnet new pit` template. Install it with `dotnet tool install --global NacreCraft.Pit`; [PIT](../PIT/pit.md#install) covers the template and the optional MCP server.

## Next

- [Architecture](../Architecture/architecture.md)
- [Protocol](../Architecture/protocol.md)
- [Modules](../Architecture/modules.md)
