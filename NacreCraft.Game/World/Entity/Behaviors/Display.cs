using System.Numerics;
using NacreCraft.Codec;
using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Network.Chat;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util;
using ChatComponent = NacreCraft.Network.Chat.Component;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Entity;

//Display base of the block/item/text display entities, maps to vanilla net.minecraft.world.entity.Display
//Carries the synced transformation, billboard, brightness, shadow, view range, culling size and glow color, plus NBT persistence
public abstract class Display : NacreCraft.Registry.Entity
{
    public const int NO_BRIGHTNESS_OVERRIDE = -1;
    public const int NO_GLOW_COLOR_OVERRIDE = -1;
    public const string TAG_POS_ROT_INTERPOLATION_DURATION = "teleport_duration";
    public const string TAG_TRANSFORMATION_INTERPOLATION_DURATION = "interpolation_duration";
    public const string TAG_TRANSFORMATION_START_INTERPOLATION = "start_interpolation";
    public const string TAG_TRANSFORMATION = "transformation";
    public const string TAG_BILLBOARD = "billboard";
    public const string TAG_BRIGHTNESS = "brightness";
    public const string TAG_VIEW_RANGE = "view_range";
    public const string TAG_SHADOW_RADIUS = "shadow_radius";
    public const string TAG_SHADOW_STRENGTH = "shadow_strength";
    public const string TAG_WIDTH = "width";
    public const string TAG_HEIGHT = "height";
    public const string TAG_GLOW_COLOR_OVERRIDE = "glow_color_override";

    //BillboardConstraints how a display faces the camera, maps to vanilla Display.BillboardConstraints
    public enum BillboardConstraints
    {
        Fixed = 0,
        Vertical = 1,
        Horizontal = 2,
        Center = 3,
    }

    public static class BillboardConstraintsExtensions
    {
        public static readonly Codec<BillboardConstraints> Codec = new StringEnumCodec<BillboardConstraints>(
            (BillboardConstraints.Fixed, "fixed"),
            (BillboardConstraints.Vertical, "vertical"),
            (BillboardConstraints.Horizontal, "horizontal"),
            (BillboardConstraints.Center, "center"));

        public static readonly Codec<BillboardConstraints> CODEC = Codec;

        public static byte GetId(BillboardConstraints value) => (byte)value;

        public static string GetSerializedName(BillboardConstraints value) => value switch
        {
            BillboardConstraints.Fixed => "fixed",
            BillboardConstraints.Vertical => "vertical",
            BillboardConstraints.Horizontal => "horizontal",
            BillboardConstraints.Center => "center",
            _ => "fixed",
        };

        public static BillboardConstraints ById(byte id) => id switch
        {
            1 => BillboardConstraints.Vertical,
            2 => BillboardConstraints.Horizontal,
            3 => BillboardConstraints.Center,
            _ => BillboardConstraints.Fixed,
        };
    }

    //GenericInterpolator interpolates a render value from 0 to 1, maps to vanilla Display.GenericInterpolator
    public interface GenericInterpolator<T>
    {
        T Get(float progress);

        public static GenericInterpolator<T> Constant(T value) => new ConstantInterpolator<T>(value);
    }

    private sealed class ConstantInterpolator<T>(T value) : GenericInterpolator<T>
    {
        public T Get(float progress) => value;
    }

    private sealed class TransformationInterpolator(Transformation previous, Transformation current)
        : GenericInterpolator<Transformation>
    {
        public Transformation Get(float progress)
            => progress >= 1f ? current : previous.Slerp(current, progress);
    }

    public interface FloatInterpolator
    {
        float Get(float progress);

        public static FloatInterpolator Constant(float value) => new ConstantFloatInterpolator(value);
    }

    private sealed class ConstantFloatInterpolator(float value) : FloatInterpolator
    {
        public float Get(float progress) => value;
    }

    private sealed class LinearFloatInterpolator(float previous, float current) : FloatInterpolator
    {
        public float Get(float progress) => Mth.Lerp(progress, previous, current);
    }

    public interface IntInterpolator
    {
        int Get(float progress);

        public static IntInterpolator Constant(int value) => new ConstantIntInterpolator(value);
    }

    private sealed class ConstantIntInterpolator(int value) : IntInterpolator
    {
        public int Get(float progress) => value;
    }

    private sealed class LinearIntInterpolator(int previous, int current) : IntInterpolator
    {
        public int Get(float progress) => Mth.LerpInt(progress, previous, current);
    }

    private sealed class ColorInterpolator(int previous, int current) : IntInterpolator
    {
        public int Get(float progress) => NacreCraft.Util.ARGB.SrgbLerp(progress, previous, current);
    }

    //RenderState the interpolated values consumed by the renderer, maps to vanilla Display.RenderState
    public sealed record RenderState(GenericInterpolator<Transformation> Transformation,
        BillboardConstraints BillboardConstraints, int BrightnessOverride, FloatInterpolator ShadowRadius,
        FloatInterpolator ShadowStrength, int GlowColorOverride)
    {
        public GenericInterpolator<Transformation> transformation() => Transformation;
        public BillboardConstraints billboardConstraints() => BillboardConstraints;
        public int brightnessOverride() => BrightnessOverride;
        public FloatInterpolator shadowRadius() => ShadowRadius;
        public FloatInterpolator shadowStrength() => ShadowStrength;
        public int glowColorOverride() => GlowColorOverride;
    }

    public static readonly EntityDataAccessor<int> DATA_TRANSFORMATION_INTERPOLATION_START_DELTA_TICKS_ID =
        new(8, EntityDataSerializers.IntId);
    public static readonly EntityDataAccessor<int> DATA_TRANSFORMATION_INTERPOLATION_DURATION_ID =
        new(9, EntityDataSerializers.IntId);
    public static readonly EntityDataAccessor<int> DATA_POS_ROT_INTERPOLATION_DURATION_ID =
        new(10, EntityDataSerializers.IntId);
    public static readonly EntityDataAccessor<Vector3> DATA_TRANSLATION_ID =
        new(11, EntityDataSerializers.Vector3Id);
    public static readonly EntityDataAccessor<Vector3> DATA_SCALE_ID =
        new(12, EntityDataSerializers.Vector3Id);
    public static readonly EntityDataAccessor<Quaternion> DATA_LEFT_ROTATION_ID =
        new(13, EntityDataSerializers.QuaternionId);
    public static readonly EntityDataAccessor<Quaternion> DATA_RIGHT_ROTATION_ID =
        new(14, EntityDataSerializers.QuaternionId);
    public static readonly EntityDataAccessor<byte> DATA_BILLBOARD_RENDER_CONSTRAINTS_ID =
        new(15, EntityDataSerializers.Byte);
    public static readonly EntityDataAccessor<int> DATA_BRIGHTNESS_OVERRIDE_ID =
        new(16, EntityDataSerializers.IntId);
    public static readonly EntityDataAccessor<float> DATA_VIEW_RANGE_ID =
        new(17, EntityDataSerializers.FloatId);
    public static readonly EntityDataAccessor<float> DATA_SHADOW_RADIUS_ID =
        new(18, EntityDataSerializers.FloatId);
    public static readonly EntityDataAccessor<float> DATA_SHADOW_STRENGTH_ID =
        new(19, EntityDataSerializers.FloatId);
    public static readonly EntityDataAccessor<float> DATA_WIDTH_ID =
        new(20, EntityDataSerializers.FloatId);
    public static readonly EntityDataAccessor<float> DATA_HEIGHT_ID =
        new(21, EntityDataSerializers.FloatId);
    public static readonly EntityDataAccessor<int> DATA_GLOW_COLOR_OVERRIDE_ID =
        new(22, EntityDataSerializers.IntId);

    private readonly EntityType<object> _type;
    private readonly InterpolationHandler _interpolation;
    private long _interpolationStartClientTick = long.MinValue;
    private int _interpolationDuration;
    private float _lastProgress;
    private AABB _cullingBoundingBox;
    private bool _noCulling = true;
    protected bool UpdateRenderState;
    private bool _updateStartTick;
    private bool _updateInterpolationDuration;
    private RenderState? _renderState;

    protected Display(EntityType<object> type, object? level = null)
    {
        _type = type;
        Level = level;
        NoPhysics = true;
        _interpolation = new InterpolationHandler(this, 0);
        SyncedData.Define(DATA_POS_ROT_INTERPOLATION_DURATION_ID, 0);
        SyncedData.Define(DATA_TRANSFORMATION_INTERPOLATION_START_DELTA_TICKS_ID, 0);
        SyncedData.Define(DATA_TRANSFORMATION_INTERPOLATION_DURATION_ID, 0);
        SyncedData.Define(DATA_TRANSLATION_ID, Vector3.Zero);
        SyncedData.Define(DATA_SCALE_ID, Vector3.One);
        SyncedData.Define(DATA_LEFT_ROTATION_ID, Quaternion.Identity);
        SyncedData.Define(DATA_RIGHT_ROTATION_ID, Quaternion.Identity);
        SyncedData.Define(DATA_BILLBOARD_RENDER_CONSTRAINTS_ID, (byte)BillboardConstraints.Fixed);
        SyncedData.Define(DATA_BRIGHTNESS_OVERRIDE_ID, NO_BRIGHTNESS_OVERRIDE);
        SyncedData.Define(DATA_VIEW_RANGE_ID, 1f);
        SyncedData.Define(DATA_SHADOW_RADIUS_ID, 0f);
        SyncedData.Define(DATA_SHADOW_STRENGTH_ID, 1f);
        SyncedData.Define(DATA_WIDTH_ID, 0f);
        SyncedData.Define(DATA_HEIGHT_ID, 0f);
        SyncedData.Define(DATA_GLOW_COLOR_OVERRIDE_ID, NO_GLOW_COLOR_OVERRIDE);
        _cullingBoundingBox = new AABB(Pos.X, Pos.Y, Pos.Z, Pos.X, Pos.Y, Pos.Z);
    }

    public override Identifier Id => _type.Id;
    public override EntityType<object>? Type => _type;

    protected abstract void UpdateRenderSubState(bool shouldInterpolate, float progress);

    public override void Tick()
    {
        TickBase();
        if (Vehicle is { IsRemoved: true }) StopRiding();
    }

    public InterpolationHandler GetInterpolation() => _interpolation;
    public InterpolationHandler Interpolation => _interpolation;

    public override void OnSyncedDataUpdated<T>(EntityDataAccessor<T> accessor)
    {
        if (accessor.Index == DATA_HEIGHT_ID.Index || accessor.Index == DATA_WIDTH_ID.Index)
            UpdateCulling();
        if (accessor.Index == DATA_TRANSFORMATION_INTERPOLATION_START_DELTA_TICKS_ID.Index)
            _updateStartTick = true;
        if (accessor.Index == DATA_POS_ROT_INTERPOLATION_DURATION_ID.Index)
            _interpolation.SetInterpolationLength(GetPosRotInterpolationDuration());
        if (accessor.Index == DATA_TRANSFORMATION_INTERPOLATION_DURATION_ID.Index)
            _updateInterpolationDuration = true;
        if (accessor.Index is >= 3 and <= 8 || accessor.Index is 10 or 11)
            UpdateRenderState = true;
        base.OnSyncedDataUpdated(accessor);
    }

    public bool HurtServer(ServerLevel level, NacreCraft.Game.World.Damage.DamageSource source, float amount) => false;

    public override bool Hurt(float amount, Vec3? knockbackSource = null) => false;

    public Transformation GetTransformation()
        => new(SyncedData.Get(DATA_TRANSLATION_ID), SyncedData.Get(DATA_LEFT_ROTATION_ID),
            SyncedData.Get(DATA_SCALE_ID), SyncedData.Get(DATA_RIGHT_ROTATION_ID));

    public void SetTransformation(Transformation transformation)
    {
        SyncedData.Set(DATA_TRANSLATION_ID, transformation.Translation);
        SyncedData.Set(DATA_LEFT_ROTATION_ID, transformation.LeftRotation);
        SyncedData.Set(DATA_SCALE_ID, transformation.Scale);
        SyncedData.Set(DATA_RIGHT_ROTATION_ID, transformation.RightRotation);
    }

    public Vector3 GetTranslation() => SyncedData.Get(DATA_TRANSLATION_ID);
    public void SetTranslation(Vector3 translation) => SyncedData.Set(DATA_TRANSLATION_ID, translation);
    public Vector3 GetScale() => SyncedData.Get(DATA_SCALE_ID);
    public void SetScale(Vector3 scale) => SyncedData.Set(DATA_SCALE_ID, scale);
    public Quaternion GetLeftRotation() => SyncedData.Get(DATA_LEFT_ROTATION_ID);
    public void SetLeftRotation(Quaternion rotation) => SyncedData.Set(DATA_LEFT_ROTATION_ID, rotation);
    public Quaternion GetRightRotation() => SyncedData.Get(DATA_RIGHT_ROTATION_ID);
    public void SetRightRotation(Quaternion rotation) => SyncedData.Set(DATA_RIGHT_ROTATION_ID, rotation);

    public int GetTransformationInterpolationDuration() => SyncedData.Get(DATA_TRANSFORMATION_INTERPOLATION_DURATION_ID);
    public void SetTransformationInterpolationDuration(int duration)
        => SyncedData.Set(DATA_TRANSFORMATION_INTERPOLATION_DURATION_ID, duration);
    public int GetTransformationInterpolationDelay() => SyncedData.Get(DATA_TRANSFORMATION_INTERPOLATION_START_DELTA_TICKS_ID);
    public void SetTransformationInterpolationDelay(int ticks)
        => SyncedData.Set(DATA_TRANSFORMATION_INTERPOLATION_START_DELTA_TICKS_ID, ticks, true);
    public int GetPosRotInterpolationDuration() => SyncedData.Get(DATA_POS_ROT_INTERPOLATION_DURATION_ID);
    public void SetPosRotInterpolationDuration(int duration)
        => SyncedData.Set(DATA_POS_ROT_INTERPOLATION_DURATION_ID, duration);

    public BillboardConstraints GetBillboardConstraints()
        => BillboardConstraintsExtensions.ById(SyncedData.Get(DATA_BILLBOARD_RENDER_CONSTRAINTS_ID));
    public void SetBillboardConstraints(BillboardConstraints constraints)
        => SyncedData.Set(DATA_BILLBOARD_RENDER_CONSTRAINTS_ID, BillboardConstraintsExtensions.GetId(constraints));

    public Brightness? GetBrightnessOverride()
    {
        var value = SyncedData.Get(DATA_BRIGHTNESS_OVERRIDE_ID);
        return value == NO_BRIGHTNESS_OVERRIDE ? null : Brightness.Unpack(value);
    }

    public void SetBrightnessOverride(Brightness? brightness)
        => SyncedData.Set(DATA_BRIGHTNESS_OVERRIDE_ID, brightness?.Pack() ?? NO_BRIGHTNESS_OVERRIDE);

    public int GetPackedBrightnessOverride() => SyncedData.Get(DATA_BRIGHTNESS_OVERRIDE_ID);

    public float GetViewRange() => SyncedData.Get(DATA_VIEW_RANGE_ID);
    public void SetViewRange(float range) => SyncedData.Set(DATA_VIEW_RANGE_ID, range);
    public float GetShadowRadius() => SyncedData.Get(DATA_SHADOW_RADIUS_ID);
    public void SetShadowRadius(float radius) => SyncedData.Set(DATA_SHADOW_RADIUS_ID, radius);
    public float GetShadowStrength() => SyncedData.Get(DATA_SHADOW_STRENGTH_ID);
    public void SetShadowStrength(float strength) => SyncedData.Set(DATA_SHADOW_STRENGTH_ID, strength);
    public float GetWidth() => SyncedData.Get(DATA_WIDTH_ID);
    public void SetWidth(float width) => SyncedData.Set(DATA_WIDTH_ID, width);
    public float GetHeight() => SyncedData.Get(DATA_HEIGHT_ID);
    public void SetHeight(float height) => SyncedData.Set(DATA_HEIGHT_ID, height);
    public int GetGlowColorOverride() => SyncedData.Get(DATA_GLOW_COLOR_OVERRIDE_ID);
    public void SetGlowColorOverride(int value) => SyncedData.Set(DATA_GLOW_COLOR_OVERRIDE_ID, value);

    public float CalculateInterpolationProgress(float partialTickTime)
    {
        var duration = _interpolationDuration;
        if (duration <= 0) return 1f;
        var ticksSinceUpdate = TickCount - _interpolationStartClientTick;
        var partialTicksSinceLastUpdate = ticksSinceUpdate + partialTickTime;
        var result = Mth.Clamp(Mth.InverseLerp(partialTicksSinceLastUpdate, 0f, duration), 0f, 1f);
        _lastProgress = result;
        return result;
    }

    public AABB GetBoundingBoxForCulling() => _cullingBoundingBox;
    public bool AffectedByCulling() => !_noCulling;

    public override void SetPos(double x, double y, double z)
    {
        base.SetPos(x, y, z);
        UpdateCulling();
    }

    private void UpdateCulling()
    {
        var width = GetWidth();
        var height = GetHeight();
        _noCulling = width == 0f || height == 0f;
        var half = width / 2f;
        _cullingBoundingBox = new AABB(Pos.X - half, Pos.Y, Pos.Z - half, Pos.X + half, Pos.Y + height, Pos.Z + half);
    }

    public override bool ShouldRenderAtSqrDistance(double distance)
        => distance < Mth.Square(GetViewRange() * 64.0 * GetViewScale());

    public override int GetTeamColor()
    {
        var glow = GetGlowColorOverride();
        return glow != NO_GLOW_COLOR_OVERRIDE ? glow : base.GetTeamColor();
    }

    public override NacreCraft.Registry.Enums.PushReaction PistonPushReaction
        => NacreCraft.Registry.Enums.PushReaction.ignore;

    public override bool IsIgnoringBlockTriggers => true;

    public RenderState? GetRenderState() => _renderState;
    public RenderState? RenderStateValue => _renderState;

    private RenderState CreateFreshRenderState()
        => new(GenericInterpolator<Transformation>.Constant(GetTransformation()), GetBillboardConstraints(),
            GetPackedBrightnessOverride(), FloatInterpolator.Constant(GetShadowRadius()),
            FloatInterpolator.Constant(GetShadowStrength()), GetGlowColorOverride());

    private RenderState CreateInterpolatedRenderState(RenderState previous, float progress)
        => new(new TransformationInterpolator(previous.Transformation.Get(progress), GetTransformation()),
            GetBillboardConstraints(), GetPackedBrightnessOverride(),
            new LinearFloatInterpolator(previous.ShadowRadius.Get(progress), GetShadowRadius()),
            new LinearFloatInterpolator(previous.ShadowStrength.Get(progress), GetShadowStrength()),
            GetGlowColorOverride());

    public void UpdateRenderStateForTick(bool force = false)
    {
        if (!force && !UpdateRenderState) return;
        UpdateRenderState = false;
        var shouldInterpolate = _interpolationDuration != 0;
        _renderState = shouldInterpolate && _renderState is not null
            ? CreateInterpolatedRenderState(_renderState, _lastProgress)
            : CreateFreshRenderState();
        UpdateRenderSubState(shouldInterpolate, _lastProgress);
    }

    protected override void AddAdditionalSaveData(NacreCraft.Nbt.CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        tag.Store(TAG_TRANSFORMATION, Transformation.ExtendedCodec, GetTransformation());
        tag.Store(TAG_BILLBOARD, BillboardConstraintsExtensions.Codec, GetBillboardConstraints());
        tag.PutInt(TAG_TRANSFORMATION_INTERPOLATION_DURATION, GetTransformationInterpolationDuration());
        tag.PutInt(TAG_POS_ROT_INTERPOLATION_DURATION, GetPosRotInterpolationDuration());
        tag.PutFloat(TAG_VIEW_RANGE, GetViewRange());
        tag.PutFloat(TAG_SHADOW_RADIUS, GetShadowRadius());
        tag.PutFloat(TAG_SHADOW_STRENGTH, GetShadowStrength());
        tag.PutFloat(TAG_WIDTH, GetWidth());
        tag.PutFloat(TAG_HEIGHT, GetHeight());
        tag.PutInt(TAG_GLOW_COLOR_OVERRIDE, GetGlowColorOverride());
        if (GetBrightnessOverride() is { } brightness)
            tag.Store(TAG_BRIGHTNESS, Brightness.Codec, brightness);
    }

    protected override void ReadAdditionalSaveData(NacreCraft.Nbt.CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        var transformation = tag.Read(TAG_TRANSFORMATION, Transformation.ExtendedCodec);
        if (transformation.IsPresent) SetTransformation(transformation.Get());
        SetTransformationInterpolationDuration(tag.GetIntOr(TAG_TRANSFORMATION_INTERPOLATION_DURATION, 0));
        SetTransformationInterpolationDelay(tag.GetIntOr(TAG_TRANSFORMATION_START_INTERPOLATION, 0));
        SetPosRotInterpolationDuration(Mth.Clamp(tag.GetIntOr(TAG_POS_ROT_INTERPOLATION_DURATION, 0), 0, 59));
        var billboard = tag.Read(TAG_BILLBOARD, BillboardConstraintsExtensions.Codec);
        SetBillboardConstraints(billboard.IsPresent ? billboard.Get() : BillboardConstraints.Fixed);
        SetViewRange(tag.GetFloat(TAG_VIEW_RANGE)?.Value ?? 1f);
        SetShadowRadius(tag.GetFloat(TAG_SHADOW_RADIUS)?.Value ?? 0f);
        SetShadowStrength(tag.GetFloat(TAG_SHADOW_STRENGTH)?.Value ?? 1f);
        SetWidth(tag.GetFloat(TAG_WIDTH)?.Value ?? 0f);
        SetHeight(tag.GetFloat(TAG_HEIGHT)?.Value ?? 0f);
        SetGlowColorOverride(tag.GetIntOr(TAG_GLOW_COLOR_OVERRIDE, NO_GLOW_COLOR_OVERRIDE));
        var brightness = tag.Read(TAG_BRIGHTNESS, Brightness.Codec);
        SetBrightnessOverride(brightness.IsPresent ? brightness.Get() : null);
    }

    //ItemDisplay displays an item stack, maps to vanilla Display.ItemDisplay
    public sealed class ItemDisplay : Display, SlotProvider
    {
        public const string TAG_ITEM = "item";
        public const string TAG_ITEM_DISPLAY = "item_display";
        public static readonly EntityDataAccessor<ItemStack> DATA_ITEM_STACK_ID =
            new(23, EntityDataSerializers.ItemStackId);
        public static readonly EntityDataAccessor<byte> DATA_ITEM_DISPLAY_ID =
            new(24, EntityDataSerializers.Byte);

        private readonly SlotAccess _slot;
        private ItemRenderState? _itemRenderState;

        public ItemDisplay(EntityType<object> type, object? level = null) : base(type, level)
        {
            SyncedData.Define(DATA_ITEM_STACK_ID, ItemStack.Empty);
            SyncedData.Define(DATA_ITEM_DISPLAY_ID, ItemDisplayContext.None.GetId());
            _slot = SlotAccess.Of(GetItemStack, SetItemStack);
        }

        public override void OnSyncedDataUpdated<T>(EntityDataAccessor<T> accessor)
        {
            base.OnSyncedDataUpdated(accessor);
            if (accessor.Index == DATA_ITEM_STACK_ID.Index || accessor.Index == DATA_ITEM_DISPLAY_ID.Index)
                UpdateRenderState = true;
        }

        public ItemStack GetItemStack() => SyncedData.Get(DATA_ITEM_STACK_ID);
        public void SetItemStack(ItemStack item) => SyncedData.Set(DATA_ITEM_STACK_ID, item);

        public ItemDisplayContext GetItemTransform()
            => ItemDisplayContextExtensions.ById(SyncedData.Get(DATA_ITEM_DISPLAY_ID));
        public void SetItemTransform(ItemDisplayContext transform)
            => SyncedData.Set(DATA_ITEM_DISPLAY_ID, transform.GetId());

        public SlotAccess? GetSlot(int slot) => slot == 0 ? _slot : null;

        public ItemRenderState? GetItemRenderState() => _itemRenderState;

        protected override void UpdateRenderSubState(bool shouldInterpolate, float progress)
            => _itemRenderState = new ItemRenderState(GetItemStack(), GetItemTransform());

        protected override void AddAdditionalSaveData(NacreCraft.Nbt.CompoundTag tag)
        {
            base.AddAdditionalSaveData(tag);
            if (!GetItemStack().IsEmpty()) ItemStack.WriteNbt(tag, TAG_ITEM, GetItemStack());
            tag.Store(TAG_ITEM_DISPLAY, ItemDisplayContextExtensions.Codec, GetItemTransform());
        }

        protected override void ReadAdditionalSaveData(NacreCraft.Nbt.CompoundTag tag)
        {
            base.ReadAdditionalSaveData(tag);
            SetItemStack(ItemStack.ReadNbt(tag.GetCompound(TAG_ITEM)));
            var transform = tag.Read(TAG_ITEM_DISPLAY, ItemDisplayContextExtensions.Codec);
            SetItemTransform(transform.IsPresent ? transform.Get() : ItemDisplayContext.None);
        }

        public sealed record ItemRenderState(ItemStack ItemStack, ItemDisplayContext ItemTransform)
        {
            public ItemStack itemStack() => ItemStack;
            public ItemDisplayContext itemTransform() => ItemTransform;
        }
    }

    //BlockDisplay displays a block state, maps to vanilla Display.BlockDisplay
    public sealed class BlockDisplay : Display
    {
        public const string TAG_BLOCK_STATE = "block_state";
        public static readonly EntityDataAccessor<int> DATA_BLOCK_STATE_ID =
            new(23, EntityDataSerializers.BlockStateId);

        private BlockRenderState? _blockRenderState;

        public BlockDisplay(EntityType<object> type, object? level = null) : base(type, level)
            => SyncedData.Define(DATA_BLOCK_STATE_ID, Blocks.AIR.DefaultBlockState.Id);

        public override void OnSyncedDataUpdated<T>(EntityDataAccessor<T> accessor)
        {
            base.OnSyncedDataUpdated(accessor);
            if (accessor.Index == DATA_BLOCK_STATE_ID.Index) UpdateRenderState = true;
        }

        public BlockState GetBlockState() => BlockStateRegistry.GetState(SyncedData.Get(DATA_BLOCK_STATE_ID));
        public void SetBlockState(BlockState state) => SyncedData.Set(DATA_BLOCK_STATE_ID, state.Id);

        public BlockRenderState? GetBlockRenderState() => _blockRenderState;

        protected override void UpdateRenderSubState(bool shouldInterpolate, float progress)
            => _blockRenderState = new BlockRenderState(GetBlockState());

        protected override void AddAdditionalSaveData(NacreCraft.Nbt.CompoundTag tag)
        {
            base.AddAdditionalSaveData(tag);
            tag.Store(TAG_BLOCK_STATE, BlockStateCodec.Instance, GetBlockState());
        }

        protected override void ReadAdditionalSaveData(NacreCraft.Nbt.CompoundTag tag)
        {
            base.ReadAdditionalSaveData(tag);
            var state = tag.Read(TAG_BLOCK_STATE, BlockStateCodec.Instance);
            SetBlockState(state.IsPresent ? state.Get() : Blocks.AIR.DefaultBlockState);
        }

        public sealed record BlockRenderState(BlockState BlockState)
        {
            public BlockState blockState() => BlockState;
        }
    }

    //TextDisplay displays a text component, maps to vanilla Display.TextDisplay
    public sealed class TextDisplay : Display
    {
        public const string TAG_TEXT = "text";
        public const string TAG_LINE_WIDTH = "line_width";
        public const string TAG_TEXT_OPACITY = "text_opacity";
        public const string TAG_BACKGROUND_COLOR = "background";
        public const string TAG_SHADOW = "shadow";
        public const string TAG_SEE_THROUGH = "see_through";
        public const string TAG_USE_DEFAULT_BACKGROUND = "default_background";
        public const string TAG_ALIGNMENT = "alignment";
        public const byte FLAG_SHADOW = 1;
        public const byte FLAG_SEE_THROUGH = 2;
        public const byte FLAG_USE_DEFAULT_BACKGROUND = 4;
        public const byte FLAG_ALIGN_LEFT = 8;
        public const byte FLAG_ALIGN_RIGHT = 16;
        public const int INITIAL_BACKGROUND = 1073741824;
        public const int INITIAL_LINE_WIDTH = 200;

        public enum Align
        {
            Center,
            Left,
            Right,
        }

        public static class AlignExtensions
        {
            public static readonly Codec<Align> Codec = new StringEnumCodec<Align>(
                (Align.Center, "center"), (Align.Left, "left"), (Align.Right, "right"));

            public static readonly Codec<Align> CODEC = Codec;

            public static string GetSerializedName(Align align) => align switch
            {
                Align.Center => "center",
                Align.Left => "left",
                Align.Right => "right",
                _ => "center",
            };
        }

        public static readonly EntityDataAccessor<ChatComponent> DATA_TEXT_ID =
            new(23, EntityDataSerializers.ComponentId);
        public static readonly EntityDataAccessor<int> DATA_LINE_WIDTH_ID =
            new(24, EntityDataSerializers.IntId);
        public static readonly EntityDataAccessor<int> DATA_BACKGROUND_COLOR_ID =
            new(25, EntityDataSerializers.IntId);
        public static readonly EntityDataAccessor<byte> DATA_TEXT_OPACITY_ID =
            new(26, EntityDataSerializers.Byte);
        public static readonly EntityDataAccessor<byte> DATA_STYLE_FLAGS_ID =
            new(27, EntityDataSerializers.Byte);

        private TextRenderState? _textRenderState;

        public TextDisplay(EntityType<object> type, object? level = null) : base(type, level)
        {
            SyncedData.Define(DATA_TEXT_ID, ChatComponent.Empty());
            SyncedData.Define(DATA_LINE_WIDTH_ID, INITIAL_LINE_WIDTH);
            SyncedData.Define(DATA_BACKGROUND_COLOR_ID, INITIAL_BACKGROUND);
            SyncedData.Define(DATA_TEXT_OPACITY_ID, (byte)255);
            SyncedData.Define(DATA_STYLE_FLAGS_ID, (byte)0);
        }

        public override void OnSyncedDataUpdated<T>(EntityDataAccessor<T> accessor)
        {
            base.OnSyncedDataUpdated(accessor);
            if (accessor.Index is >= 15 and <= 19) UpdateRenderState = true;
        }

        public ChatComponent GetText() => SyncedData.Get(DATA_TEXT_ID);
        public void SetText(ChatComponent text) => SyncedData.Set(DATA_TEXT_ID, text ?? ChatComponent.Empty());
        public int GetLineWidth() => SyncedData.Get(DATA_LINE_WIDTH_ID);
        public void SetLineWidth(int width) => SyncedData.Set(DATA_LINE_WIDTH_ID, width);
        public int GetBackgroundColor() => SyncedData.Get(DATA_BACKGROUND_COLOR_ID);
        public void SetBackgroundColor(int color) => SyncedData.Set(DATA_BACKGROUND_COLOR_ID, color);
        public byte GetTextOpacity() => SyncedData.Get(DATA_TEXT_OPACITY_ID);
        public void SetTextOpacity(byte opacity) => SyncedData.Set(DATA_TEXT_OPACITY_ID, opacity);
        public byte GetFlags() => SyncedData.Get(DATA_STYLE_FLAGS_ID);
        public void SetFlags(byte flags) => SyncedData.Set(DATA_STYLE_FLAGS_ID, flags);

        public static Align GetAlign(byte flags)
            => (flags & FLAG_ALIGN_LEFT) != 0 ? Align.Left
                : (flags & FLAG_ALIGN_RIGHT) != 0 ? Align.Right
                : Align.Center;

        public TextRenderState? GetTextRenderState() => _textRenderState;

        protected override void UpdateRenderSubState(bool shouldInterpolate, float progress)
        {
            _textRenderState = shouldInterpolate && _textRenderState is not null
                ? new TextRenderState(GetText(), GetLineWidth(),
                    new LinearIntInterpolator(_textRenderState.TextOpacity.Get(progress), GetTextOpacity()),
                    new ColorInterpolator(_textRenderState.BackgroundColor.Get(progress), GetBackgroundColor()),
                    GetFlags())
                : new TextRenderState(GetText(), GetLineWidth(), IntInterpolator.Constant(GetTextOpacity()),
                    IntInterpolator.Constant(GetBackgroundColor()), GetFlags());
        }

        protected override void AddAdditionalSaveData(NacreCraft.Nbt.CompoundTag tag)
        {
            base.AddAdditionalSaveData(tag);
            tag.Store(TAG_TEXT, ComponentSerialization.Codec, GetText());
            tag.PutInt(TAG_LINE_WIDTH, GetLineWidth());
            tag.PutInt(TAG_BACKGROUND_COLOR, GetBackgroundColor());
            tag.PutByte(TAG_TEXT_OPACITY, GetTextOpacity());
            var flags = GetFlags();
            tag.PutBoolean(TAG_SHADOW, (flags & FLAG_SHADOW) != 0);
            tag.PutBoolean(TAG_SEE_THROUGH, (flags & FLAG_SEE_THROUGH) != 0);
            tag.PutBoolean(TAG_USE_DEFAULT_BACKGROUND, (flags & FLAG_USE_DEFAULT_BACKGROUND) != 0);
            tag.Store(TAG_ALIGNMENT, AlignExtensions.Codec, GetAlign(flags));
        }

        protected override void ReadAdditionalSaveData(NacreCraft.Nbt.CompoundTag tag)
        {
            base.ReadAdditionalSaveData(tag);
            SetLineWidth(tag.GetIntOr(TAG_LINE_WIDTH, INITIAL_LINE_WIDTH));
            SetTextOpacity(tag.GetByteOr(TAG_TEXT_OPACITY, (byte)255));
            SetBackgroundColor(tag.GetIntOr(TAG_BACKGROUND_COLOR, INITIAL_BACKGROUND));
            byte flags = 0;
            if (tag.GetBooleanOr(TAG_SHADOW, false)) flags |= FLAG_SHADOW;
            if (tag.GetBooleanOr(TAG_SEE_THROUGH, false)) flags |= FLAG_SEE_THROUGH;
            if (tag.GetBooleanOr(TAG_USE_DEFAULT_BACKGROUND, false)) flags |= FLAG_USE_DEFAULT_BACKGROUND;
            var alignment = tag.Read(TAG_ALIGNMENT, AlignExtensions.Codec);
            if (alignment.IsPresent)
            {
                flags = alignment.Get() switch
                {
                    Align.Left => (byte)(flags | FLAG_ALIGN_LEFT),
                    Align.Right => (byte)(flags | FLAG_ALIGN_RIGHT),
                    _ => flags,
                };
            }
            SetFlags(flags);
            var text = tag.Read(TAG_TEXT, ComponentSerialization.Codec);
            if (text.IsPresent) SetText(text.Get());
        }

        public sealed record TextRenderState(ChatComponent Text, int LineWidth, IntInterpolator TextOpacity,
            IntInterpolator BackgroundColor, byte Flags)
        {
            public ChatComponent text() => Text;
            public int lineWidth() => LineWidth;
            public IntInterpolator textOpacity() => TextOpacity;
            public IntInterpolator backgroundColor() => BackgroundColor;
            public byte flags() => Flags;
        }
    }
}
