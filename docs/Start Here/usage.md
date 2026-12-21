# Using NacreCraft

This page covers the everyday side of a NacreCraft installation: starting the client, running a server, where the files live, and how mods are installed.

## Client

Start `NacreCraft.ClientStart` from the installation folder (see [Installation](./install.md) for the jar and asset arguments). The title screen offers:

- **Singleplayer** — starts a local world on the machine.
- **Multiplayer** — connects to a server address such as `localhost:25565` or `play.example.org`.
- **Options** — client settings.
- **Quit** — closes the client.

The client keeps its data next to the program:

| Path | Contents |
| --- | --- |
| `assets/` | Extracted jar resources and sounds |
| `logs/` | One log file per start |
| `crash-reports/` | Reports for crashes the client catches |
| `Client.Args` | Optional default arguments |

## Server

Start `NacreCraft.ServerStart` from the installation folder. Without arguments it opens the server window on a desktop; `--nogui` runs it headless.

### Console

The server always has a terminal console, with or without the window:

- Started in a terminal, the console is interactive: history, Tab completion, `Ctrl+R` search and syntax highlighting.
- With redirected stdin or stdout, it reads one command per line, which is what a script uses:

  ```powershell
  @('version', 'stop') | .\NacreCraft.ServerStart.exe --nogui
  ```

- `--noconsole` removes the terminal console entirely for wrappers that drive the server another way.
- `stop` shuts the server down cleanly; `Ctrl+C` goes through the same shutdown path.

Commands run through the same dispatcher as the vanilla console and the `/command` syntax. See [Server runtime](../Internals/server-runtime.md#console-gui-and-remote-control) for the console modes and execution details.

### Command-line flags

| Flag | Effect |
| --- | --- |
| `--nogui` / `nogui` | No server window; headless |
| `--noconsole` | No terminal console |
| `--debug` | Debug log level and the detailed log format |
| `--output-dir <path>` | Put the world, logs and other runtime data under another root |
| `--trace` | Start a runtime trace capture at boot |
| `--jar-path <path>` | Vanilla client jar for data and assets |

### server.properties

The first start generates `server.properties` next to the program. The common keys:

| Key | Meaning |
| --- | --- |
| `level-name` | World folder name, `world` by default |
| `level-seed` | Seed for a new world; empty means random |
| `server-port` | Listen port, `25565` by default |
| `online-mode` | Verify players against the account service |
| `max-players` | Player limit |
| `gamemode` | Default game mode |
| `difficulty` | World difficulty |
| `view-distance` | Chunk radius sent to players |
| `simulation-distance` | Chunk radius that ticks |
| `enable-rcon` / `enable-query` | Start the RCON or query listener |

Arguments on the command line override the file for that run.

### Files

| Path | Contents |
| --- | --- |
| `world/` | The save: region files, entities, player data, level data |
| `server.properties` | Server settings |
| `logs/` | One log file per start |
| `crash-reports/` | Crash reports, including native ones for faults managed code cannot catch |
| `mods/` | Installed mods |
| `assets/` | Extracted jar and sound resources |
| `console_history` | Recent console commands |
| `Server.Args` | Optional default arguments |

## Mods

NacreCraft loads mods from the `mods` folder in the program root, for both the client and the server. Each mod is a `.dll` with an embedded `ncmod.json` manifest; the loader scans the folder at startup, resolves dependencies and applies the declared injection rules.

- To install a mod, put its `.dll` in `mods/`.
- To disable or remove it, take the file out of the folder.
- A mod that fails to load is reported in the log and, when a window is available, in the startup error window.
- Client and server have separate `mods` folders; install a mod on each side that needs it.

To write a mod, see [Mod Development](../Modding/mod-development.md) and the [ModAPI](../Modding/modapi.md) reference. Mods can also be published and downloaded through the [mod repository](../Modding/mod-repository.md).

## Where to go next

- [Architecture](../Architecture/architecture.md) — the layers behind both sides.
- [Protocol](../Architecture/protocol.md) — the wire format and the implemented packet surface.
- [PIT](../PIT/pit.md) — building and running mods.
