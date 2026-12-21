# Installation

NacreCraft can be installed from a prebuilt release or built from source. Mod authors can also let `pit` prepare a runtime automatically.

## Requirements

- Windows 10/11, Linux or macOS.
- The .NET 10 runtime on Linux and macOS. The Windows x64 release archives carry their own runtime and custom CLR; building from source needs the .NET 10 SDK.
- A Minecraft 26.2 client jar and its asset index. NacreCraft does not redistribute Mojang assets, so the client's textures, language tables, fonts and sounds come from your own copy of the game.
- Enough disk space for the program, the extracted assets and the world.

## Install a release

The official site publishes two archives:

| Archive | Contents |
| --- | --- |
| `NacreCraft.ServerStart.tar.xz` | Dedicated server and its runtime |
| `NacreCraft.ClientStart.tar.xz` | Client and its runtime |

1. Download the archive for the side you want from the download page on <https://nacrecraft.dpdns.org>.
2. Compare its checksum with the one published next to the download.
3. Extract it. On Windows 10 and later, `tar -xf NacreCraft.ServerStart.tar.xz` works without extra tools.
4. Keep the extracted folder together: the `kernel/` directory and `runtimes/` are part of the program.

### Server

Start the server from the extracted folder:

```bash
./NacreCraft.ServerStart
```

On Windows:

```powershell
.\NacreCraft.ServerStart.exe
```

The first start creates the runtime layout in the program folder: `server.properties`, the world save, `logs/`, and `assets/` when a jar is supplied. Port and world settings come from `server.properties`; `server-port` defaults to `25565`.

To give the server the vanilla data and assets it needs, pass the client jar once. Either on the command line:

```bash
./NacreCraft.ServerStart --jar-path "/path/to/26.2.jar"
```

or keep it in `Server.Args` next to the program, one token per line:

```
# Server.Args
--jar-path "/path/to/26.2.jar"
```

Arguments in the file are merged with the command line; a key on the command line replaces the same key in the file.

### Client

The client needs the vanilla jar and the asset index. Put them in `Client.Args` next to the client executable:

```
# Client.Args
--jar-path "/path/to/26.2.jar"
--assetsDir "/path/to/assets"
--assetIndex <index name>
--sounds-dir "/path/to/sounds"
```

- `--jar-path` is the client jar. The first start extracts its `assets/` tree into the program folder.
- `--assetsDir` is the directory holding the vanilla `indexes/` and `objects/` folders.
- `--assetIndex` is the name of the index file under `assets/indexes`, without the `.json` extension.
- `--sounds-dir` is a directory holding the sound files; the client copies them into `assets/sounds` on first start.

The same keys can be passed on the command line. One token per line in the file, `#` starts a comment, and quotes group paths containing spaces.

Then start the client:

```powershell
.\NacreCraft.ClientStart.exe
```

If `--jar-path` is omitted, extraction is skipped and the client runs without the jar's resources, which is only useful for diagnostics.

## Build from source

For a development checkout, see [Build from source](./getting-started.md). It covers the SDK, the two entry projects and the build commands.

## Mod development

Mod authors normally do not assemble a runtime by hand. Install the `pit` toolchain with the dotnet CLI (`dotnet tool install --global NacreCraft.Pit`, see [PIT](../PIT/pit.md#install)), then `pit runclient` or `pit runserver` in a mod project: it downloads the matching runtime, the vanilla jar and the asset objects, and starts the side for you. See [PIT](../PIT/pit.md) for the tool itself.

## Updating

Replace the program files with the new release and keep the data:

| Keep | Why |
| --- | --- |
| `world/` | The save; back it up before any upgrade |
| `server.properties` | Port, level name and gameplay settings |
| `mods/` | Installed mods |
| `assets/` | Extracted jar and sound files |
| `Client.Args` / `Server.Args` | Your local paths |

If you used `--output-dir`, the world and logs live there instead of in the program folder.

## Troubleshooting

| Symptom | Check |
| --- | --- |
| The program exits immediately with a .NET message | Install the .NET 10 runtime matching your platform |
| The client has no textures, fonts or language besides the jar's own | `--jar-path`, `--assetsDir` and `--assetIndex` are missing or wrong |
| The server starts with no vanilla content | Pass `--jar-path` in `Server.Args` or on the command line |
| The server cannot bind its port | Change `server-port` in `server.properties` |
| A start fails | Read the newest file under `logs/` and the reports under `crash-reports/` |

Next: [Using NacreCraft](./usage.md).
