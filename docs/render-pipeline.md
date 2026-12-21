# Render pipeline

The client renderer is `Blaze3d`, a Vulkan renderer under `NacreCraft.Client/Blaze3d`. This page describes one frame: which thread owns what, how the frame graph is assembled, and how terrain, entities, GUI and post-processing reach the swapchain.

The high-level client loop is in [Client runtime](./client-runtime.md).

## Threads

| Thread | Owns |
| --- | --- |
| Window/main thread | `VulkanGuiApp.Run`, the platform event loop and command submission. |
| Tick thread (`NacreCraft.TickThread`) | `FrameTick`, world logic, camera and render-state snapshot at a 60 Hz target. |
| Render thread | `Window.Render`, frame graph recording and `GuiTick` for input/layout. |
| Section mesh workers | 2–4 workers building chunk section meshes. |
| Light worker | Light propagation (not a render thread). |

Input events are queued by the platform callbacks and drained by `PollInput` on the render/GUI side. The tick thread never touches Vulkan objects.

## Frame graph

`Blaze3d.Framegraph` provides `FrameGraphBuilder` and `FramePass`. A pass declares color and depth attachments, a render area and a descriptor; `CommandEncoder` records it.

The default frame has two passes:

```text
world pass   clear color + depth, draw terrain (Solid → Cutout → Translucent),
             entities, moving blocks, gizmos
GUI pass     LoadOp=Load, no depth, draw widgets, text and overlays on top
```

When a screen requests background blur, the GUI is split into three segments:

```text
BeforeBlur → offscreen
horizontal blur → temp
vertical blur → scene
AfterBlur → scene (LoadOp=Load)
```

`GuiRenderer.FirstMeshIndexAfterBlur` marks where the GUI mesh list is cut. The blur targets are `Rgba8Unorm` textures with sampler and uniform resources created once per swapchain size.

`RenderPassDescriptor` names each pass (`world`, `gui`, `blur-before`, `blur-h`, `blur-v`, ...), which makes a validation error or a GPU capture readable.

## Terrain

`LevelRenderer` draws the level through a `SectionRenderDispatcher`:

1. `BlockTextureCollector` gathers block textures from the resource manager.
2. `BlockTextureAtlas` builds a 2048 px atlas. A failure falls back to a placeholder atlas so world rendering still runs.
3. `BlockModelLoader` reads block models; `BlockModelBaker` bakes them against the atlas; `BlockStateModelMapper` maps block states to models.
4. `SectionRenderDispatcher` builds section meshes on its worker pool.
5. `LevelRenderer` submits the sections in layer order: solid, cutout, translucent.

The world pass binds two uniforms by name: `DynamicTransforms` (identity for the world pass) and `Projection` (view-projection). It binds `Sampler0` to the block atlas and `Sampler1` to the lightmap.

Entities use `EntityRenderDispatcher`; moving blocks have their own `MovingBlockRenderer` and mesh builder. Gizmos are collected through `Game.Gizmos` and drawn by the level renderer.

## GUI

`GuiRenderer` consumes a `GuiRenderState` snapshot:

- The tick thread builds game state and camera state.
- The render thread builds the GUI scene, runs layout, and snapshots the draw list.
- `ScreenManager` owns the screen stack; `GameScreen`, `TitleScreen`, container screens and overlays are all screens.
- Font glyphs come from the atlas/font providers; textures are resolved through the `ResourceManager`.

A screen switch is queued with `SubmitGui` so the render thread never sees a half-replaced tree.

## Pipelines and shaders

`RenderPipelines` declares the static pipeline family. `PipelineCache` compiles and caches a `CompiledRenderPipeline` per pipeline description and render target format.

- Shaders are written in GLSL and compiled to SPIR-V with Veldrid.SPIRV.
- `ShaderManager` applies `ShaderDefines` as preprocessor macros.
- `BindGroupLayouts` describes the descriptor sets; `GpuDescriptorSet` binds them.
- `NC_PRECHECK_PIPELINES=1` precompiles every static render-type pipeline at startup and logs `Pipeline precheck finished: compiled=N failed=M`. This catches a missing shader or a layout mismatch before the first draw.

`MainTarget`, `RenderTarget` and `TextureTarget` describe the swapchain and offscreen targets. Resizing recreates the swapchain and the world/blur resources; `SwapchainRecreated` lets `ScreenManager` re-layout.

## Render state

`GameRenderState` is the snapshot the renderers read:

- window width/height and GUI scale;
- render distance, FOV and glint speed;
- camera position, block position, rotation, orientation, projection and view matrices;
- game time.

`MinecraftClient.UpdateRenderState` fills it each game tick. The render thread reads the latest snapshot; it never reads the live player or level objects directly.

## Textures and resources

- `TextureManager` registers and resolves textures by `PackIdentifier`.
- Block and item atlases are separate; the item atlas is created alongside the GUI resources.
- `ReloadResources` drops GUI texture/font caches when a resource pack reload finishes.
- The world atlas is rebuilt only when the world renderer is created; a full pack reload that changes block textures requires the world resources to be recreated.

## Diagnostics

| Switch | Output |
| --- | --- |
| `NC_PRECHECK_PIPELINES=1` | Compiles all static pipelines at startup and logs failures. |
| `NC_DEBUG_GIZMOS=1` | Emits a debug box and line around the local player. |
| `NC_DEBUG_ENTITIES=1` | Registers the debug quad entity renderer and entity debug output. |
| `--trace` | Client EventPipe capture including the `ClientTrace` provider. |

The client FPS window is reported by `MinecraftClient.GetFps`; the tick rate is logged by `VulkanGuiApp.TickThreadLoop` under `--debug`.

## Limits

- Vulkan only; there is no OpenGL or Direct3D backend.
- One world pass and one GUI pass. There is no deferred or clustered lighting pass yet.
- The block atlas is fixed at 2048 px; too many sprites fall back to the placeholder atlas.
- A resource pack reload does not rebuild the world atlas; restart the client to see changed block textures.
- The renderer assumes the swapchain format and depth format it creates; a platform that cannot provide them fails at startup.
- GPU timestamps and some debug overlays are incomplete; the CPU-side frame timing is the reliable number.

See [Client runtime](./client-runtime.md) for the loop that drives these frames.
