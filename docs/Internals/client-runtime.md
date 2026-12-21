# Client runtime

The client is `NacreCraft.ClientStart` calling `ClientMain.Run`, which constructs `MinecraftClient` and runs its loop. The process startup order is in [Lifecycle](../Architecture/lifecycle.md); this page covers the running client: the two loop modes, the render pipeline, GUI dispatch, connection and resource reloads.

## Process shape

```text
ClientStart.Program
  → mod bootstrap
  → ClientMain.Run
      → kernel, assets, options, packs, registries
      → VulkanGuiApp (unless --nogui)
      → new MinecraftClient(...)
      → Run()
```

`MinecraftClient` owns:

- the `GameConfig` loaded from `options.txt`;
- the `ClientLevel` and `LocalPlayer`;
- the `Camera`;
- the `ScreenManager` when a window exists;
- the resource manager, pack repository and language table;
- the world renderer, block atlas and section mesh dispatchers;
- the telemetry manager (compiled in only with `EnableTelemetry=true`).

## Two loop modes

### Window-driven

With a Vulkan window, `VulkanGuiApp.Run` owns the platform loop. It raises:

- `FrameTick` → `MinecraftClient.GameTick(delta)` on the game tick thread;
- `GuiTick` → `MinecraftClient.GuiTick(delta)` on the render thread.

The split keeps world logic independent of frame rate while input, layout, hover and widget animation follow the rendered frame.

### Headless

With `--nogui`, no Vulkan pipeline is created. `MinecraftClient.Run` runs a `while (_running)` loop at a 60 FPS target, calling `GameTick` and sleeping for the remaining frame budget. Everything before the window is still loaded: assets, packs, registries and resources.

## Game tick

`GameTick` runs in this order:

1. Drain tasks queued with `Submit`.
2. Tick the connection, processing received packets.
3. Tick the client level. The level advances by the server-reported tick rate, so a frozen server stops entity animation.
4. Tick the local player, at most ten catch-up steps per frame.
5. Update the light texture.
6. Update the camera from the player position and FOV.
7. Publish the render state: window size and GUI scale, render distance, FOV, camera position/rotation/projection, game time.
8. Emit debug gizmos when `NC_DEBUG_GIZMOS=1`.
9. Update frame timing and the FPS window, then the world telemetry session.

`NC_DEBUG_ENTITIES=1` registers a debug quad entity renderer and enables entity debug output.

## GUI tick

`GuiTick`:

1. Runs GUI tasks queued with `SubmitGui` — screen switches and container changes are queued rather than applied from game or network threads.
2. Polls input.
3. Re-layouts the screen tree if a layout is dirty.
4. Updates the window.
5. Ticks the active screen (hover, animation, widget state).

`ScreenManager` owns the screen stack. `SetScreen`, `PushScreen` and `PopScreen` are the public entry points; a screen switch from a network callback goes through `SubmitGui`.

## Render pipeline

The renderer is `Blaze3d`, built on Silk.NET Vulkan:

- **VulkanGuiApp** creates the instance, device, swapchain, render passes, pipelines, descriptor sets and the frame graph.
- **Block atlas** — `BlockTextureCollector` gathers block textures from the resource manager; `BlockTextureAtlas` builds a 2048 px atlas. A failure falls back to a placeholder atlas rather than disabling world rendering.
- **Model bakery** — `BlockModelLoader` reads block models, `BlockModelBaker` bakes them against the atlas, `BlockStateModelMapper` maps block states to models.
- **Section meshing** — `SectionRenderDispatcher` builds chunk section meshes on a small worker pool (2–4 workers), keeping the render thread free.
- **Level renderer** — `LevelRenderer` draws terrain, entities, moving blocks and gizmos; `EntityRenderDispatcher` holds entity renderers.
- **GUI renderer** — `GuiRenderer`, `ScreenManager` and the screen tree render the HUD, containers and menus.

The first time the swapchain exists, `EnsureWorldRenderer` builds the atlas and renderers. It is idempotent and retries on later ticks if the device is not ready.

## Connection

`ConnectServer(host, port)` starts `ClientConnector.Connect` on a background thread. The connection goes through login, configuration and play. On entering the world:

- the screen switches to `GameScreen`;
- the local player's connection is attached and its acknowledgement state reset;
- a world telemetry session starts;
- the client game packet listener wires container screens: a chest open switches to `ChestScreen`, closing it returns to `GameScreen`.

`--quickPlayMultiplayer host:port` calls `ConnectServer` immediately after construction, before `Run` blocks.

## Resource reloads

`ReloadResourcePacks`:

1. Re-applies the saved pack selection to the pack repository.
2. Rebuilds the resource manager from the selected packs.
3. Writes the selection back to `options.txt`.
4. Reloads GUI textures and fonts.
5. Rebuilds the current screen.

The startup path also uses this chain with a loading overlay. Pack files dropped into `resourcepacks/` while the client runs are picked up by an explicit reload.

## Assets

The client needs more than the jar:

- `--jar-path` supplies `assets/` and `data/`;
- `--assetsDir` and `--assetIndex` supply the launcher objects, including language files, fonts and sounds that the jar does not carry;
- `--sounds-dir` copies the audio directory into `assets/sounds`.

Without these, the client still starts, but textures, fonts, sounds and translations are missing or fall back to placeholders.

## Audio

`Blaze3d.Audio` wraps OpenAL through Silk.NET: device enumeration, listener transform, channels, sound buffers and a library. The soft OpenAL native package ships with the client. The audio library is initialized separately from the window loop; if OpenAL cannot open a device, the affected sounds are silent.

## Telemetry

`ClientTelemetryManager` is compiled only when `EnableTelemetry=true`; the property defaults to false. The client also creates load-time events for the pre-window and total load steps. With telemetry disabled, the managers are inert and the event send is a no-op.

## Limits

- The renderer is Vulkan-only. There is no OpenGL fallback.
- `--nogui` is a headless loop, not a dedicated-server replacement; it still loads client resources.
- Client chunk rendering depends on the server sending chunk data; the client does not generate terrain at startup.
- Container screens are wired for chest-like menus; other menu types currently do not open a screen.
- The client does not load world presets or level stems; singleplayer world creation is not part of this runtime page.

See [Client and server split](../Architecture/client-server-split.md) for how the client assembly relates to the game layer.
