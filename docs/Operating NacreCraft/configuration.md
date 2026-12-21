# Configuration

NacreCraft reads configuration from four places: an argument file, the command line, a properties file and environment variables. This page describes how they combine, which layer wins, and what each file accepts.

## Precedence

```text
Server.Args / Client.Args     baseline tokens
        │
        ▼
command line                  a key present here removes the file's occurrences
        │
        ▼
kernel flags/options          consumed by LaunchOptions
        │
        ▼
GameOptions                   remaining flags, options and positionals
        │
        ├─ Server: server.properties, then matching command-line options
        └─ Client: options.txt, then --demo / --fullscreen
        │
        ▼
AppPaths                      --output-dir chooses the root every path comes from
```

Two early decisions read the real process command line rather than the merged array: the failure-window GUI check, `--no-restart`, and the loader's `--debug` diagnostics. A token that exists only in `Server.Args`/`Client.Args` is still seen by the kernel and by `GameOptions`, but not by those three checks.

## Argument files

`Server.Args` and `Client.Args` sit in the program root and are read before anything parses arguments.

Format:

- One token per whitespace run; blank lines and `#` comments are skipped.
- Single or double quotes group a token containing spaces.
- `--opt value` and `--opt=value` are both accepted.
- A `#` after a token starts a comment on that line.

Merge rule: for every key present on the command line, all matching tokens (and a following value token) are removed from the file, then the command line is appended. The file is never rewritten.

Example `Server.Args`:

```text
# baseline for this installation
--nogui
--output-dir D:/srv/nacrecraft
--jar-path D:/srv/versions/26.2/client.jar
--server-port 25565
```

A command line of `--server-port 25566` then runs on port 25566 while keeping the rest of the file.

## Command-line flags

### Shared

| Flag | Meaning |
| --- | --- |
| `--debug` | Debug log level on console and file, verbose format, loader injection diagnostics. `--agent` is only honoured with it. |
| `--trace` | Start an EventPipe capture under `traces/`. |
| `--output-dir <path>` | Replace the program root for every generated path. |
| `--jar-path <path>` | Read assets and data from a Minecraft jar. |
| `--sounds-dir <path>` | Copy the audio directory into `assets/sounds`. |
| `--no-restart` | Do not restart to attach the native layer. Native crash reports and ReJIT are unavailable for the run. |
| `--agent <path>` | Debug only: load an agent assembly and call its static parameterless entry (`libmain` by default, or `NACRECRAFT_AGENT_ENTRY`). |

### Server

| Flag | Meaning |
| --- | --- |
| `--nogui` or `nogui` | Do not open the Avalonia server window. |
| `--noconsole` | Do not start the terminal command console. |
| `--potato` | Windows easter egg: use the potato window and taskbar icon. |
| `--server-port <n>` | Override the matching `server.properties` key for this run. Any other option whose name matches a property key works the same way. |

### Client

| Flag | Meaning |
| --- | --- |
| `--nogui` | Skip the Vulkan window and run the headless loop. |
| `--demo` | Force demo mode for this run. |
| `--fullscreen` | Force fullscreen for this run. |
| `--quickPlayMultiplayer <host:port>` | Connect immediately after startup. IPv6 literals use `[::1]:25565`. |
| `--assetsDir <path>` | Launcher assets directory containing `indexes/` and `objects/`. |
| `--assetIndex <name>` | Asset index name; the newest index is used when omitted. |

`--noconsole`, `--potato` and the server property overrides are server-only. `--demo`, `--fullscreen`, `--quickPlayMultiplayer`, `--assetsDir` and `--assetIndex` are client-only. Unknown flags are collected by `GameOptions` and otherwise ignored.

## server.properties

The file lives in the program root. If it is missing, NacreCraft writes a complete default file. If it exists, keys added by newer builds are filled in without overwriting values already present.

Command-line options are applied on top of the file for one run. Only keys the file already declares are taken; the file is not rewritten. Because the generated file contains every supported key, a launch option such as `--server-port 25566` normally finds its key.

The full schema is `DedicatedServerProperties`; the generated file is the authoritative list. Groups:

| Group | Keys |
| --- | --- |
| Network | `server-port`, `server-ip`, `online-mode`, `network-compression-threshold`, `rate-limit`, `prevent-proxy-connections`, `use-native-transport`, `enable-query`, `query.port`, `enable-rcon`, `rcon.port`, `rcon.password`, `broadcast-rcon-to-ops` |
| World | `level-name`, `level-seed`, `level-type`, `generator-settings`, `generate-structures`, `allow-nether`, `max-world-size`, `max-chained-neighbor-updates`, `sync-chunk-writes`, `region-file-compression` |
| Players | `max-players`, `gamemode`, `force-gamemode`, `difficulty`, `hardcore`, `pvp`, `allow-flight`, `view-distance`, `simulation-distance`, `player-idle-timeout`, `white-list`, `enforce-whitelist`, `spawn-protection`, `op-permission-level`, `function-permission-level` |
| Spawning | `spawn-animals`, `spawn-monsters`, `spawn-npcs` |
| Status and packs | `motd`, `enable-status`, `hide-online-players`, `status-heartbeat-interval`, `entity-broadcast-range-percentage`, `resource-pack`, `resource-pack-id`, `resource-pack-sha1`, `resource-pack-prompt`, `require-resource-pack`, `initial-enabled-packs`, `initial-disabled-packs` |
| Management | `management-server-enabled`, `management-server-host`, `management-server-port`, `management-server-secret`, `management-server-allowed-origins`, `management-server-tls-enabled`, `management-server-tls-keystore`, `management-server-tls-keystore-password` |
| Runtime | `max-tick-time`, `auto-save`, `pause-when-empty-seconds`, `enable-jmx-monitoring`, `accepts-transfers`, `log-ips`, `enforce-secure-profile`, `text-filtering-config`, `text-filtering-version` |
| NacreCraft | `nc-language` (default `en_us`), `nc-debug-commands` (default `false`) |

`nc-debug-commands` registers the `/debug` command tree. It is off by default because that tree can change blocks and spawn entities directly.

Commands such as `/difficulty`, `/defaultgamemode` and `/whitelist` write their key back to `server.properties`.

## options.txt

The client file lives in the program root and uses the vanilla key names for the settings NC implements:

| Key | Default | Meaning |
| --- | --- | --- |
| `renderDistance` | `12` | Render distance in chunks, clamped to 2–32. |
| `fov` | `70` | Field of view, clamped to 30–110. |
| `gamma` | `0.5` | Brightness, clamped to 0–1. |
| `fullscreen` | `false` | Fullscreen window. |
| `fullscreenVideoMode` | empty | `1920x1080@60` form; empty uses the monitor's current mode. |
| `enableVsync` | `true` | Vertical sync. |
| `demo` | `false` | Demo mode. |
| `lang` | `en_us` | Language code. |
| `chatVisibility` | `2` | `0` hidden, `1` system, `2` all. |
| `mouseSensitivity` | `1.0` | Mouse sensitivity, 0–2. |
| `mainHand` | `right` | `left` or `right`. |
| `resourcePacks` | empty | Enabled pack ids in priority order. |

The file is written back when the client applies a pack selection or changes a setting. A missing file means the defaults above; it is created on the first write.

## Environment variables

| Variable | Effect |
| --- | --- |
| `NC_STACK_RESERVE_KB` | Stack reserve kept for overflow dispatch in NCLR. Default `384`, capped at half the thread stack, read once per process. |
| `NC_CONFIG_DIR` | Explicit directory for NCLR startup JSON files (`nacre-*.json`); otherwise `APP_CONTEXT_BASE_DIRECTORY`, then the executable directory. See [Startup static optimization](../NCLR/runtime-startup-optimization.md). |
| `NC_STATIC_OPT` | Set to `0`, `false` or `off` to disable `nacre-jit.json` static JIT hints and precompilation; enabled by default. |
| `NC_RUNTIME_OPT` | Set to `0`, `false` or `off` to disable `nacre-runtime.json` GC and thread-pool presets; enabled by default. |
| `NC_PROFILE_TRACE` | Set to `1` to print `NCPROF:` diagnostics for NCLR startup configuration, matching, JIT decisions and precompilation to stderr. |
| `NC_NATIVE_PATH` | Explicit path to `nacrecraft_native` instead of the search beside the executable and under `runtimes/<rid>/native`. |
| `NC_NATIVE_ATTACHED` | Internal marker set on the restarted child. `1` prevents another restart. |
| `CORECLR_ENABLE_PROFILING`, `CORECLR_PROFILER`, `CORECLR_PROFILER_PATH` | Set by the native relaunch. A pre-existing `CORECLR_PROFILER_PATH` is not overwritten: NacreCraft reuses it when it names its own native library, and otherwise leaves the other profiler in place. |
| `NACRECRAFT_PACKET_LOG` | `1` logs every packet sent and received. High volume; use only while diagnosing a connection. |
| `NACRECRAFT_GC_LOG` | Set to `0` to stop the per-GC debug lines from the GC monitor. |
| `NACRECRAFT_JIT_LOG` | Set to `0` to stop the per-method JIT lines. |
| `NACRECRAFT_JIT_WHITELIST` | Set to `0` to count JIT events from every assembly, not only NacreCraft's. |
| `NACRECRAFT_THEME` | Server GUI theme: `light` or `dark`; anything else follows the system. |
| `NACRECRAFT_AGENT_ENTRY` | Entry method name for `--agent`. Default `libmain`. |
| `max.bg.threads` | Caps the shared executor thread count, 1–255. |
| `DISPLAY`, `WAYLAND_DISPLAY` | Used to decide whether a server GUI can open on Linux. |

A pre-existing `CORECLR_PROFILER_PATH` is respected rather than overwritten. When it points at `nacrecraft_native`, the process already carries the native layer and does not restart. When it points at another profiler, NacreCraft leaves that profiler in place and runs without native crash reports or ReJIT.

The NCLR startup JSON files and switches are described in [Startup static optimization](../NCLR/runtime-startup-optimization.md); catchable stack overflow is described in [Catchable stack overflow](../NCLR/runtime-stack-overflow.md).

## Where files go

`--output-dir` replaces `AppPaths.BaseDirectory`; everything below follows it:

| Path | Content |
| --- | --- |
| `logs/` | Timestamped session logs and `.tar.zst` archives. |
| `crash-reports/` | Managed, early and native crash reports. |
| `traces/` | `.nettrace` captures from `--trace`. |
| `assets/`, `data/`, `pack.mcmeta` | Extracted jar content. |
| `resourcepacks/`, `datapacks/` | User packs. |
| `mods/` | Mod dlls, one embedded `ncmod.json` each. |
| `world/` | The default level directory, named by `level-name`. |

See [Diagnostics](./diagnostics.md) for the file names and [Installation](../Start%20Here/install.md) for the release layout.
