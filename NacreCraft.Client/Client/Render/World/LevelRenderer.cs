using System.Numerics;
using System.Runtime.InteropServices;
using NacreCraft.Client.Level;
using NacreCraft.Client.Render.Culling;
using NacreCraft.Client.Render.Entity;
using NacreCraft.Client.Blaze3d.Systems;
using NacreCraft.Client.Blaze3d.Buffers;
using NacreCraft.Client.Blaze3d.Textures;
using NacreCraft.Client.Blaze3d.Shaders;
using NacreCraft.Client.Blaze3d.Vertex;
using NacreCraft.Client.Blaze3d.Vulkan;
using NacreCraft.Client.Blaze3d.Platform;
using NacreCraft.Client.Blaze3d.Font;
using NacreCraft.Client.Blaze3d.Pipeline;
using NacreCraft.Client.Render;
using NacreCraft.Client.Render.Particle;
using NacreCraft.Primitives;
using NacreCraft.Client.Blaze3d.Resource;
using NacreCraft.Client.Blaze3d.Audio;
using NacreCraft.Client.Blaze3d.Framegraph;
using NacreCraft.Client.Blaze3d.Preprocessor;
using NacreCraft.Client.Blaze3d.Util;
using NacreCraft.Logging;
using NacreCraft.Client.Render.Model;
using NacreCraft.Client.Render.Texture;
using NacreCraft.Client.Render.Texture.Atlas;
using NacreCraft.Client.Render.Item;
using NacreCraft.Client.Render.Entity.State;
using NacreCraft.Client.Render.State.Gui;
using NacreCraft.Client.Gui;
using NacreCraft.Client.Gui.Render;
using NacreCraft.Client.Gui.Render.State;
using NacreCraft.Client.Gui.Render.Pip;
using NacreCraft.Client.Gui.Navigation;
using NacreCraft.Client.Gui.Layouts;
using NacreCraft.Client.Gui.Font;
using NacreCraft.Client.Gui.Font.Providers;
using NacreCraft.Client.Gui.Font.Glyphs;
using NacreCraft.Client.Model;
using NacreCraft.Client.Model.Geom;
using NacreCraft.Client.Resources.Metadata.Gui;

namespace NacreCraft.Client.Render.World;

//LevelRenderer world rendering main entry, maps to vanilla LevelRenderer
//W8 rework: removed synchronous StagedVertexBuffer building, holds a SectionRenderDispatcher for async compiling; the Render thread only does Upload+Draw
//Prepare builds the frustum and calls dispatcher.SetCameraPosition to trigger a ViewArea diff, enqueueing newly visible sections for compile
//Upload calls dispatcher.UploadTerrainBuffers to upload compiled meshes inside the Lock
//Draw iterates EnumerateVisibleSections in Solid→Cutout→Translucent order and submits via GetSectionSlice
//One DrawCall per section: 100 sections = 300 DrawCalls; uber buffer batching left as an optimization
//Vertex format is the 20-byte compact chunk format; vertices are section-local and the section origin goes through a push constant
//Subscribes to level.SectionDirty and forwards to dispatcher.MarkDirty, spreading to itself + 6 neighbors
public sealed class LevelRenderer : IDisposable, IWorldRenderer
{
    private readonly ClientLevel _level;
    private readonly Camera _camera;
    private readonly SectionRenderDispatcher _dispatcher;
    private readonly Action<SectionPos> _sectionDirtyHandler;
    private readonly Action<SectionPos> _chunkUnloadedHandler;
    private readonly GpuBufferPool _bufferPool;
    //Visible section buffer reused across frames to avoid allocating a List every frame
    private readonly List<RenderSection> _visibleSectionBuffer = new();
    //Draw batch scratch reused every frame: the batches of the current layer plus the flat command list they index
    private readonly List<ChunkDrawBatch> _batches = new();
    private readonly List<IndirectDrawCommand> _commands = new();
    //_indirectCommands host-visible buffer holding this frame's batched indirect draw commands, grown on demand
    private GpuBuffer? _indirectCommands;
    private long _indirectCapacity;
    //_multiDrawIndirect whether the device accepts more than one command in a single DrawIndexedIndirect call
    private bool _multiDrawIndirect;

    //This frame's frustum; built in Prepare and reused by Draw
    private Frustum? _frustum;
    //This frame's total vertex count; accumulated in Draw for F3 display
    private int _totalVertexCount;
    //EntityDispatcher entity render dispatcher; null means no entity rendering, injected by the Game layer
    public EntityRenderDispatcher? EntityDispatcher { get; set; }

    //MovingBlocks moving block render pass; null means no rendering of advancing pistons, injected by the Game layer
    public MovingBlockRenderer? MovingBlocks { get; set; }

    //Particles client particle simulation drawn as camera-facing quads after entities
    public ParticleEngine? Particles { get; set; }

    //Gizmos collected debug gizmos drawn at the end of the world pass, injected by the client
    public NacreCraft.Game.Gizmos.SimpleGizmoCollector? Gizmos { get; set; }

    private MultiBufferSource.BufferSource? _gizmoBuffers;

    //Performance metrics for GameScreen's F3 display
    public int SectionCount => _dispatcher.SectionCount;
    public int VisibleSectionCount => _dispatcher.VisibleSectionCount;
    public int TotalVertexCount => _totalVertexCount;
    public int DrawCallCount { get; private set; }

    //ViewProj this frame's view*proj matrix; VulkanGuiApp reads this property to upload the set 0 UBO
    public Matrix4x4 ViewProj => _camera.GetViewProjMatrix();

    public LevelRenderer(ClientLevel level, Camera camera, SectionRenderDispatcher dispatcher, GpuBufferPool bufferPool)
    {
        _level = level;
        _camera = camera;
        _dispatcher = dispatcher;
        _bufferPool = bufferPool;
        _sectionDirtyHandler = pos => _dispatcher.MarkDirty(pos);
        _level.SectionDirty += _sectionDirtyHandler;
        //On chunk unload, clean up RenderSection and release GPU buffers to prevent leaks
        //UnloadSection holds the Lock to prevent racing with the Render thread's Upload/Draw over buffer references
        _chunkUnloadedHandler = pos =>
        {
            _dispatcher.Lock();
            try { _dispatcher.UnloadSection(pos); }
            finally { _dispatcher.Unlock(); }
        };
        _level.ChunkUnloaded += _chunkUnloadedHandler;
    }

    //Prepare builds the frustum and calls dispatcher.SetCameraPosition to trigger a ViewArea diff, enqueueing newly visible sections for compile
    //W7 synchronous traversal Build removed; mesh building moved to the dispatcher's background thread
    public void Prepare()
    {
        _frustum = new Frustum(_camera.GetViewProjMatrix());
        _dispatcher.SetCameraPosition(_camera, _frustum);
        PrepareEntities();
        //Advancing pistons are re-baked every frame; the displacement changes with ticks and a static mesh cannot carry it
        MovingBlocks?.Prepare();
    }

    //PrepareEntities converts client entities into render states for the entity dispatcher
    //Types without a registered renderer are skipped by the dispatcher itself; no type filtering here
    private void PrepareEntities()
    {
        var entities = EntityDispatcher;
        if (entities is null) return;
        entities.ClearEntities();
        foreach (var entity in _level.Entities)
        {
            var typeName = entity.Type.Id.ToString();
            var age = _level.TickCount - entity.SpawnedAtTick;
            //Walk speed comes from the synced velocity; the phase integrates with the age so a moving mob swings its limbs
            var speed = Math.Clamp((float)Math.Sqrt(entity.Velocity.X * entity.Velocity.X
                + entity.Velocity.Z * entity.Velocity.Z) * 4f, 0f, 1f);
            var blockPos = new BlockPos(
                (int)Math.Floor(entity.Pos.X), (int)Math.Floor(entity.Pos.Y), (int)Math.Floor(entity.Pos.Z));
            var lightCoords = (_level.GetBlockLight(blockPos) << 4) | (_level.GetSkyLight(blockPos) << 20);
            object? customData = entity.DroppedItem;
            if (typeName is "minecraft:guardian" or "minecraft:elder_guardian"
                && entity.Data.TryGetValue(1, out var targetId) && targetId is int guardianTarget && guardianTarget != 0
                && _level.TryGetEntity(guardianTarget, out var targetEntity) && targetEntity is not null)
                customData = targetEntity.Pos;
            var state = new EntityRenderState
            {
                Position = new Vector3((float)entity.Pos.X, (float)entity.Pos.Y, (float)entity.Pos.Z),
                //YRot is head yaw relative to the body, matching vanilla LivingEntityRenderState.yRot
                YRot = NacreCraft.Util.Mth.WrapDegrees((entity.HeadYaw ?? entity.YRot) - entity.YRot),
                XRot = entity.XRot,
                YBodyRot = entity.YRot,
                Name = typeName,
                //Age in ticks is derived from the client world tick; when the world is frozen the count does not advance, so animation stops
                AgeInTicks = age,
                BobOffset = entity.BobOffset,
                WalkAnimationSpeed = speed,
                WalkAnimationPos = age * 0.4f * speed,
                LightCoords = lightCoords,
                IsBaby = IsBabyEntity(entity),
                Equipment = entity.Equipment.Count > 0
                    ? new Dictionary<NacreCraft.Game.World.Entity.EquipmentSlot, NacreCraft.Game.World.Items.ItemStack>(entity.Equipment)
                    : null,
                Source = entity,
                //Business data the renderer needs is passed through here; the Gpu layer does not know entity types
                CustomData = customData,
            };
            ExtractVariantState(entity, state);
            entities.AddEntity(typeName, state);
        }
        AddDebugItemEntity(entities);
        AddDebugMobs(entities);
        entities.Prepare(_camera.Position, _level);
    }

    //AddDebugMobs lays one of every registered mob model in front of the camera, enabled with NC_DEBUG_MOBS=1
    //It exercises the model layers, skin textures and living-entity transform without a server
    private void AddDebugMobs(EntityRenderDispatcher entities)
    {
        var setting = Environment.GetEnvironmentVariable("NC_DEBUG_MOBS");
        if (string.IsNullOrEmpty(setting) || setting == "0") return;
        string[] types;
        if (setting == "1")
        {
            types = new[]
            {
                "minecraft:player", "minecraft:zombie", "minecraft:skeleton", "minecraft:creeper",
                "minecraft:cow", "minecraft:pig", "minecraft:sheep", "minecraft:chicken", "minecraft:spider"
            };
        }
        else
        {
            types = setting.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }
        var origin = _camera.Position + _camera.Forward * 5f;
        var debugEquipment = CreateDebugEquipment();
        //Optional debug floor: NC_DEBUG_MOB_FLOOR=1 places stone under the lineup so shadows can be verified without a server
        if (Environment.GetEnvironmentVariable("NC_DEBUG_MOB_FLOOR") == "1")
        {
            var floorY = (int)Math.Floor(origin.Y) - 1;
            for (var i = 0; i < types.Length; i++)
            {
                var px = (int)Math.Floor(origin.X + (i - types.Length / 2) * 1.4f);
                var pz = (int)Math.Floor(origin.Z);
                for (var dx = -1; dx <= 1; dx++)
                for (var dz = -1; dz <= 2; dz++)
                    _level.SetBlockState(new BlockPos(px + dx, floorY, pz + dz),
                        NacreCraft.Game.World.Level.Block.Blocks.STONE.DefaultBlockState);
            }
        }
        for (var i = 0; i < types.Length; i++)
        {
            var type = types[i];
            var isBaby = false;
            if (type.StartsWith("baby:", StringComparison.OrdinalIgnoreCase))
            {
                isBaby = true;
                type = type[5..];
            }
            string? debugVariant = null;
            var variantIndex = type.IndexOf('@');
            if (variantIndex >= 0)
            {
                debugVariant = type[(variantIndex + 1)..];
                type = type[..variantIndex];
            }
            if (type == "quad") type = "nc:debug_quad";
            else if (!type.Contains(':')) type = "minecraft:" + type;
            var state = new EntityRenderState
            {
                Position = origin + new Vector3((i - types.Length / 2) * 1.4f, 0f, 0f),
                //YRot is the relative head yaw; zero faces along the body, which debug mobs yaw 180 degrees
                YRot = 0f,
                YBodyRot = 180f,
                XRot = 0f,
                AgeInTicks = _level.TickCount,
                WalkAnimationPos = _level.TickCount * 0.4f,
                WalkAnimationSpeed = 0.4f,
                LightCoords = 0xF000F0,
                Name = type,
                IsBaby = isBaby,
                Equipment = debugEquipment
            };
            ApplyDebugVariant(type, debugVariant, state);
            entities.AddEntity(type, state);
        }
    }

    //ApplyDebugVariant applies a '@variant' suffix on debug mob names (e.g. cow@cold, sheep@red, sheep@sheared)
    private static void ApplyDebugVariant(string type, string? variant, EntityRenderState state)
    {
        if (string.IsNullOrEmpty(variant)) return;
        var path = type.Contains(':') ? type.Split(':', 2)[1] : type;
        variant = variant.ToLowerInvariant();
        switch (path)
        {
            case "cow" when variant is "cold" or "warm":
                state.VariantModel = variant;
                state.VariantTexture = Identifier.WithDefaultNamespace($"entity/cow/cow_{variant}");
                state.BabyVariantTexture = Identifier.WithDefaultNamespace($"entity/cow/cow_{variant}_baby");
                break;
            case "pig" when variant is "cold":
                state.VariantModel = variant;
                state.VariantTexture = Identifier.WithDefaultNamespace("entity/pig/pig_cold");
                state.BabyVariantTexture = Identifier.WithDefaultNamespace("entity/pig/pig_cold_baby");
                break;
            case "chicken" when variant is "cold":
                state.VariantModel = variant;
                state.VariantTexture = Identifier.WithDefaultNamespace("entity/chicken/chicken_cold");
                state.BabyVariantTexture = Identifier.WithDefaultNamespace("entity/chicken/chicken_cold_baby");
                break;
            case "mooshroom" when variant is "brown" or "red":
                state.VariantTexture = Identifier.WithDefaultNamespace($"entity/cow/mooshroom_{variant}");
                state.BabyVariantTexture = Identifier.WithDefaultNamespace($"entity/cow/mooshroom_{variant}_baby");
                break;
            case "sheep" when variant is "sheared":
                state.IsSheared = true;
                break;
            case "sheep":
            {
                var color = NacreCraft.Game.World.Items.DyeColor.Values
                    .FirstOrDefault(c => string.Equals(c.Name, variant, StringComparison.OrdinalIgnoreCase));
                if (color is not null) state.WoolColor = color.TextureDiffuseColor;
                break;
            }
        }
    }

    //ExtractVariantState reads NC-local synced metadata for sheep wool and cow/pig/chicken model variants
    private static void ExtractVariantState(ClientLevel.ClientEntity entity, EntityRenderState state)
    {
        var path = entity.Type.Id.Path;
        switch (path)
        {
            case "sheep":
                if (entity.Data.TryGetValue(0, out var wool) && wool is byte woolByte)
                {
                    state.IsSheared = (woolByte & 0x10) != 0;
                    state.WoolColor = NacreCraft.Game.World.Items.DyeColor.ById(woolByte & 0x0F).TextureDiffuseColor;
                }
                break;
            case "cow":
                if (entity.Data.TryGetValue(0, out var cowValue)
                    && cowValue is NacreCraft.Registry.Holder<NacreCraft.Registry.CowVariant> cowHolder
                    && cowHolder.Value is NacreCraft.Game.World.Entity.Animal.Cow.CowVariant cowVariant)
                {
                    state.VariantModel = cowVariant.ModelAndTexture.Model
                        == NacreCraft.Game.World.Entity.Animal.Cow.CowVariant.ModelType.Cold ? "cold"
                        : cowVariant.ModelAndTexture.Model == NacreCraft.Game.World.Entity.Animal.Cow.CowVariant.ModelType.Warm ? "warm"
                        : "normal";
                    state.VariantTexture = cowVariant.ModelAndTexture.Asset.TexturePath;
                    state.BabyVariantTexture = cowVariant.BabyTexture.TexturePath;
                }
                break;
            case "mooshroom":
                var brown = entity.Data.TryGetValue(0, out var mushroomType) && mushroomType is int typeId && typeId == 1;
                state.VariantTexture = Identifier.WithDefaultNamespace(
                    brown ? "entity/cow/mooshroom_brown" : "entity/cow/mooshroom_red");
                state.BabyVariantTexture = Identifier.WithDefaultNamespace(
                    brown ? "entity/cow/mooshroom_brown_baby" : "entity/cow/mooshroom_red_baby");
                break;
            case "pig":
                if (entity.Data.TryGetValue(1, out var pigValue)
                    && pigValue is NacreCraft.Registry.Holder<NacreCraft.Registry.PigVariant> pigHolder
                    && pigHolder.Value is NacreCraft.Game.World.Entity.Animal.Pig.PigVariant pigVariant)
                {
                    state.VariantModel = pigVariant.ModelAndTexture.Model
                        == NacreCraft.Game.World.Entity.Animal.Pig.PigVariant.ModelType.Cold ? "cold" : "normal";
                    state.VariantTexture = pigVariant.ModelAndTexture.Asset.TexturePath;
                    state.BabyVariantTexture = pigVariant.BabyTexture.TexturePath;
                }
                break;
            case "chicken":
                if (entity.Data.TryGetValue(0, out var chickenValue)
                    && chickenValue is NacreCraft.Registry.Holder<NacreCraft.Registry.ChickenVariant> chickenHolder
                    && chickenHolder.Value is NacreCraft.Game.World.Entity.Animal.Chicken.ChickenVariant chickenVariant)
                {
                    state.VariantModel = chickenVariant.ModelAndTexture.Model
                        == NacreCraft.Game.World.Entity.Animal.Chicken.ChickenVariant.ModelType.Cold ? "cold" : "normal";
                    state.VariantTexture = chickenVariant.ModelAndTexture.Asset.TexturePath;
                    state.BabyVariantTexture = chickenVariant.BabyTexture.TexturePath;
                }
                break;
        }
    }

    //CreateDebugEquipment synthesizes a full armor set when NC_DEBUG_MOB_ARMOR names an equipment asset (e.g. iron)
    private static Dictionary<NacreCraft.Game.World.Entity.EquipmentSlot, NacreCraft.Game.World.Items.ItemStack>? CreateDebugEquipment()
    {
        var setting = Environment.GetEnvironmentVariable("NC_DEBUG_MOB_ARMOR");
        if (string.IsNullOrEmpty(setting) || setting == "0") return null;
        var assetName = setting == "1" ? "iron" : setting;
        var result = new Dictionary<NacreCraft.Game.World.Entity.EquipmentSlot, NacreCraft.Game.World.Items.ItemStack>();
        foreach (var slot in new[]
                 {
                     NacreCraft.Game.World.Entity.EquipmentSlot.HEAD,
                     NacreCraft.Game.World.Entity.EquipmentSlot.CHEST,
                     NacreCraft.Game.World.Entity.EquipmentSlot.LEGS,
                     NacreCraft.Game.World.Entity.EquipmentSlot.FEET
                 })
        {
            var stack = new NacreCraft.Game.World.Items.ItemStack(
                NacreCraft.Game.World.Items.Items.STONE.BuiltInRegistryHolder, 1,
                NacreCraft.Game.World.Items.Component.DataComponentPatch.Empty);
            var equippable = NacreCraft.Game.World.Items.Equipment.Equippable.CreateBuilder(slot)
                .SetAsset(NacreCraft.Game.World.Items.Equipment.EquipmentAssets.CreateId(assetName))
                .Build();
            stack.Set(NacreCraft.Game.World.Items.DataComponents.EQUIPPABLE, equippable);
            result[slot] = stack;
        }
        return result;
    }

    //IsBabyEntity reads the synced metadata baby flag for the zombie family
    private static bool IsBabyEntity(ClientLevel.ClientEntity entity)
    {
        var path = entity.Type.Id.Path;
        return path is "zombie" or "husk" or "drowned" or "zombie_villager" or "zombified_piglin"
               && entity.Data.TryGetValue(0, out var value) && value is bool baby && baby;
    }

    //AddDebugEntity diagnostic: one dropped stone item in front of the camera, enabled with NC_DEBUG_ENTITIES=1
    //It exercises the ItemEntityRenderer -> RenderTypes.ItemCutout path with the real block model and atlas
    private static bool s_debugEntityLogged;
    private static NacreCraft.Game.World.Items.ItemStack? s_debugStack;

    private void AddDebugItemEntity(EntityRenderDispatcher entities)
    {
        if (Environment.GetEnvironmentVariable("NC_DEBUG_ENTITIES") != "1") return;
        if (!s_debugEntityLogged)
        {
            s_debugEntityLogged = true;
            Log.Info("Debug entity enabled");
        }
        s_debugStack ??= new NacreCraft.Game.World.Items.ItemStack(
            NacreCraft.Game.World.Items.Items.STONE.BuiltInRegistryHolder, 1,
            NacreCraft.Game.World.Items.Component.DataComponentPatch.Empty);
        entities.AddEntity(NacreCraft.Game.World.Entity.EntityTypes.ITEM.Id.ToString(), new EntityRenderState
        {
            Position = _camera.Position + _camera.Forward * 3f - new Vector3(0f, 0.5f, 0f),
            Name = "debug_item",
            AgeInTicks = _level.TickCount,
            LightCoords = 0xF000F0,
            CustomData = s_debugStack
        });
    }

    //Upload calls dispatcher.UploadTerrainBuffers to upload compiled meshes inside the Lock into GpuBufferPool-borrowed buffers
    //The device parameter is kept for IWorldRenderer signature compatibility; the dispatcher internally uses the device bound to GpuBufferPool
    public void Upload(GpuDevice device)
    {
        //Cached once: whether a single indirect call may carry more than one command
        _multiDrawIndirect = device.GetDeviceInfo().Features.MultiDrawIndirect;
        _dispatcher.Lock();
        try { _dispatcher.UploadTerrainBuffers(); }
        finally { _dispatcher.Unlock(); }
        EntityDispatcher?.Upload(device);
        MovingBlocks?.Upload(device);
    }

    //Draw iterates visible sections in Solid→Cutout→Translucent order and submits via GetSectionSlice
    //Pipeline switches per layer: one SetPipeline+bindGlobals per layer, one DrawCall per layer within a section
    //Traversal inside the Lock ensures buffer references are not reclaimed between Upload and Draw
    public void Draw(RenderPass pass, Action<RenderPass> bindGlobals)
    {
        DrawCallCount = 0;
        _totalVertexCount = 0;
        if (_frustum is null) return;
        _dispatcher.Lock();
        try
        {
            _visibleSectionBuffer.Clear();
            var cameraPos = _camera.Position;
            foreach (var section in _dispatcher.EnumerateVisibleSections(_frustum))
            {
                var dx = cameraPos.X - ((section.Pos.X << 4) + 8);
                var dy = cameraPos.Y - ((section.Pos.Y << 4) + 8);
                var dz = cameraPos.Z - ((section.Pos.Z << 4) + 8);
                section.CameraDistanceSq = dx * dx + dy * dy + dz * dz;
                _visibleSectionBuffer.Add(section);
                if (section.Mesh is not null) _totalVertexCount += section.Mesh.TotalVertexCount;
            }
            //Sort by region so the region origin is pushed once per contiguous run instead of once per section
            _visibleSectionBuffer.Sort(static (a, b) => a.RegionKey.CompareTo(b.RegionKey));
            foreach (var layer in s_layers)
            {
                var pipeline = layer switch
                {
                    RenderLayer.Solid => WorldRenderPipelines.SOLID_TERRAIN,
                    RenderLayer.Cutout => WorldRenderPipelines.CUTOUT_TERRAIN,
                    RenderLayer.Translucent => WorldRenderPipelines.TRANSLUCENT_TERRAIN,
                    _ => throw new InvalidOperationException($"Unknown RenderLayer {layer}")
                };
                pass.SetPipeline(pipeline);
                bindGlobals(pass);
                //The terrain pipeline enables VK_DYNAMIC_STATE_SCISSOR, so CmdSetScissor must be called before draw or driver behavior is undefined
                pass.DisableScissor();
                DrawLayer(pass, layer);
            }
        }
        finally { _dispatcher.Unlock(); }
        //Moving blocks use the terrain pipelines and are drawn after chunks in the same pass
        if (MovingBlocks is not null)
        {
            MovingBlocks.Draw(pass, bindGlobals);
            DrawCallCount += MovingBlocks.LastDrawCallCount;
        }
        //Entities and gizmos both use the RenderType batcher, whose transforms come from RenderSystem's projection and
        //dynamic uniform rings; one reset per frame is enough, so it happens before either batch runs
        var hasEntities = EntityDispatcher is { HasContent: true };
        var hasParticles = Particles is { HasContent: true };
        if (hasEntities || hasParticles || Gizmos is not null)
            RenderSystem.ResetDynamicUniforms();

        //Entity rendering comes after terrain in the same world pass; depth test ensures correct occlusion
        if (hasEntities)
        {
            EntityDispatcher!.Draw(pass, bindGlobals);
            DrawCallCount += EntityDispatcher.LastDrawCallCount;
        }

        //Particles use the RenderType batcher after entities and before gizmos
        if (hasParticles && _bufferPool.Device is { } particleDevice)
        {
            Particles!.Render(pass, _camera, particleDevice);
            DrawCallCount += Particles.LastDrawCallCount;
        }

        //Gizmos use the RenderType batcher and draw last so they overlay world geometry
        if (Gizmos is not null && _bufferPool.Device is { } device)
        {
            _gizmoBuffers ??= new MultiBufferSource.BufferSource(device);
            NacreCraft.Client.Render.Gizmos.GizmoRenderer.Draw(Gizmos, _gizmoBuffers);
            _gizmoBuffers.EndBatch(pass);
            DrawCallCount += 1;
        }
    }

    //DrawLayer collects the layer's visible sections into batches sharing one vertex block and one index block,
    //then submits each batch with a single DrawIndexedIndirect
    //Sections arrive grouped by region, and within a region the arena hands neighbouring sections neighbouring
    //ranges, so batches stay large
    private void DrawLayer(RenderPass pass, RenderLayer layer)
    {
        CollectBatches(layer);
        if (_batches.Count == 0) return;
        var commandBytes = MemoryMarshal.AsBytes(CollectionsMarshal.AsSpan(_commands));
        var commandBuffer = EnsureIndirectCapacity(commandBytes.Length);
        using (var view = commandBuffer.Map(0, commandBytes.Length, false, true))
            commandBytes.CopyTo(view.Data);

        foreach (var batch in _batches)
        {
            //The region origin is the only per-batch constant; the section slot baked into each vertex picks the rest
            var origin = new Vector4(batch.Region.Pos.X << 7, batch.Region.Pos.Y << 6, batch.Region.Pos.Z << 7, 0f);
            pass.SetPushConstant(MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref origin, 1)));
            pass.SetVertexBuffer(0, batch.VertexBuffer.Slice());
            pass.SetIndexBuffer(batch.IndexBuffer, NacreCraft.Client.Blaze3d.IndexType.Int);
            if (_multiDrawIndirect && batch.CommandCount > 1)
            {
                pass.DrawIndexedIndirect(
                    commandBuffer.Slice((long)batch.FirstCommand * IndirectDrawCommand.Size, (long)batch.CommandCount * IndirectDrawCommand.Size),
                    batch.CommandCount);
                DrawCallCount++;
            }
            else
            {
                //Without multiDrawIndirect a batch still goes out as indirect commands, one call each
                for (var i = 0; i < batch.CommandCount; i++)
                {
                    pass.DrawIndexedIndirect(
                        commandBuffer.Slice((long)(batch.FirstCommand + i) * IndirectDrawCommand.Size, IndirectDrawCommand.Size), 1);
                    DrawCallCount++;
                }
            }
        }
    }

    //CollectBatches walks the sorted visible sections and groups consecutive ones that share both arena buffers
    private void CollectBatches(RenderLayer layer)
    {
        //Translucent surfaces must go back to front; reordering the commands is enough, since the vertex data
        //stays where it is and only the submission order changes
        if (layer == RenderLayer.Translucent)
            _visibleSectionBuffer.Sort(static (a, b) => b.CameraDistanceSq.CompareTo(a.CameraDistanceSq));
        _batches.Clear();
        _commands.Clear();
        ChunkDrawBatch? current = null;
        foreach (var section in _visibleSectionBuffer)
        {
            var slice = _dispatcher.GetSectionSlice(section.Pos, layer);
            if (slice is null) continue;
            if (section.Region is not { } region) continue;
            var value = slice.Value;
            if (current is null
                || !ReferenceEquals(current.Region, region)
                || !ReferenceEquals(current.VertexBuffer, value.VertexBuffer)
                || !ReferenceEquals(current.IndexBuffer, value.IndexBuffer))
            {
                current = new ChunkDrawBatch(region, value.VertexBuffer, value.IndexBuffer, _commands.Count);
                _batches.Add(current);
            }
            current.CommandCount++;
            _commands.Add(new IndirectDrawCommand
            {
                IndexCount = (uint)value.IndexCount,
                InstanceCount = 1,
                FirstIndex = (uint)value.FirstIndex,
                VertexOffset = value.BaseVertex,
                FirstInstance = 0
            });
        }
    }

    //EnsureIndirectCapacity returns a command buffer large enough for the frame, growing it when needed
    private GpuBuffer EnsureIndirectCapacity(long bytes)
    {
        if (_indirectCommands is not null && _indirectCapacity >= bytes) return _indirectCommands;
        if (_indirectCommands is not null)
        {
            _bufferPool.ReturnBuffer(_indirectCommands);
            _indirectCommands = null;
        }
        var capacity = Math.Max(4096L, bytes);
        _indirectCommands = _bufferPool.GetBuffer(capacity, GpuBuffer.UsageIndirectParameters | GpuBuffer.UsageCopyDst);
        _indirectCapacity = capacity;
        return _indirectCommands;
    }

    public void Dispose()
    {
        _level.SectionDirty -= _sectionDirtyHandler;
        _level.ChunkUnloaded -= _chunkUnloadedHandler;
        if (_indirectCommands is not null)
        {
            _bufferPool.ReturnBuffer(_indirectCommands);
            _indirectCommands = null;
            _indirectCapacity = 0;
        }
        //The entity dispatcher is disposed along with world rendering; it holds vertex/index buffers borrowed from the buffer pool
        EntityDispatcher?.Dispose();
        EntityDispatcher = null;
        MovingBlocks?.Dispose();
        MovingBlocks = null;
        Particles = null;
        _gizmoBuffers?.Dispose();
        _gizmoBuffers = null;
        Gizmos = null;
    }

    private static readonly RenderLayer[] s_layers = { RenderLayer.Solid, RenderLayer.Cutout, RenderLayer.Translucent };

    //ChunkDrawBatch one indirect draw batch: a region plus the arena buffers its sections share
    private sealed class ChunkDrawBatch
    {
        public ChunkDrawBatch(RenderRegion region, GpuBuffer vertexBuffer, GpuBuffer indexBuffer, int firstCommand)
        {
            Region = region;
            VertexBuffer = vertexBuffer;
            IndexBuffer = indexBuffer;
            FirstCommand = firstCommand;
        }

        public RenderRegion Region { get; }
        public GpuBuffer VertexBuffer { get; }
        public GpuBuffer IndexBuffer { get; }
        public int FirstCommand { get; }
        public int CommandCount { get; set; }
    }

    //IndirectDrawCommand the VkDrawIndexedIndirectCommand layout, 20 bytes
    [StructLayout(LayoutKind.Sequential, Size = Size)]
    private struct IndirectDrawCommand
    {
        public const int Size = 20;
        public uint IndexCount;
        public uint InstanceCount;
        public uint FirstIndex;
        public int VertexOffset;
        public uint FirstInstance;
    }
}
