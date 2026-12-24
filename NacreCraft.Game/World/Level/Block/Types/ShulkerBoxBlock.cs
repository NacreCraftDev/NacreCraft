using NacreCraft.Codec;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity.Monster;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using StructureMirror = NacreCraft.Game.World.Level.LevelGen.Structure.Mirror;
using StructureRotation = NacreCraft.Game.World.Level.LevelGen.Structure.Rotation;
using StructureTransforms = NacreCraft.Game.World.Level.LevelGen.Structure.StructureTransforms;
using GameStats = NacreCraft.Game.Stats.Stats;

namespace NacreCraft.Game.World.Level.Block;

//ShulkerBoxBlock shulker box, maps to vanilla net.minecraft.world.level.block.ShulkerBoxBlock
//A directional container block; opening it shows the shulker box menu and its lid animation moves entities in the way
public class ShulkerBoxBlock : BaseEntityBlock
{
    //CODEC block definition codec, maps to vanilla ShulkerBoxBlock.CODEC
    //Fields follow vanilla order: optional color then properties
    public static readonly MapCodec<NacreCraft.Registry.Block> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of2<ShulkerBoxBlock, Optional<DyeColor>, BlockPropertiesUnit>(
            BlockCodecs.DyeColorCodec.OptionalFieldOf("color")
                .ForGetter<ShulkerBoxBlock, Optional<DyeColor>>(block =>
                    Optional<DyeColor>.OfNullable(block.GetColor())),
            BlockCodecs.PropertiesField<ShulkerBoxBlock>(),
            (color, _) =>
            {
                DyeColor? dye = color.IsPresent ? color.Get() : null;
                return new ShulkerBoxBlock(dye is null ? "shulker_box" : dye.Name + "_shulker_box", dye);
            }));

    private readonly string _name;
    private readonly DyeColor? _color;

    private static readonly Dictionary<Direction, VoxelShape> OpenSupportShapes =
        Shapes.RotateAll(NacreCraft.Registry.Block.BoxZ(16.0, 0.0, 1.0));

    public ShulkerBoxBlock(string name) : this(name, ColorFromName(name)) { }

    public ShulkerBoxBlock(string name, DyeColor? color) : base(name)
    {
        _name = name;
        _color = color;
    }

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //ExplosionResistance shulker box blast resistance 2, maps to vanilla strength(2.0f)
    public override float ExplosionResistance => 2.0f;

    //Properties states follow facing in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["facing"] = BlockStateProperties.FacingProperty,
    };

    //Vanilla registers the default state with facing up regardless of property order
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState().SetValue(BlockStateProperties.FacingProperty,
            NacreCraft.Registry.Enums.Direction.up);

    //DestroySpeed shulker box hardness 2, maps to vanilla strength(2.0f)
    public override float DestroySpeed => 2.0f;

    //Shulker boxes do not occlude light and cannot be pushed, maps to vanilla noOcclusion and pushReaction(DESTROY)
    public override bool CanOcclude => false;

    public override NacreCraft.Registry.Enums.PushReaction PushReaction =>
        NacreCraft.Registry.Enums.PushReaction.destroy;

    //PropagatesSkylightDown a shulker box always blocks sky light, maps to vanilla propagatesSkylightDown returning false
    public override bool PropagatesSkylightDown(BlockState state) => false;

    //GetColor the dye color of the box, null for the uncolored shulker box, maps to vanilla getColor
    public DyeColor? GetColor() => _color;

    //NewBlockEntity creates the shulker box block entity holding the 27 slots and lid animation, maps to vanilla newBlockEntity
    public override BlockEntity? NewBlockEntity(BlockPos pos, BlockState state) => new ShulkerBoxBlockEntity(pos);

    //UseOn right-click opens the shulker box menu when the lid can open, maps to vanilla useWithoutItem
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state, Direction face)
    {
        if (level.GetBlockEntity<ShulkerBoxBlockEntity>(pos) is { } shulker && CanOpen(state, level, pos, shulker))
        {
            player.OpenMenu(shulker);
            player.AwardStat(GameStats.Custom.Get(GameStats.CustomStat("open_shulker_box")));
        }
        return true;
    }

    private static bool CanOpen(BlockState state, ServerLevel level, BlockPos pos, ShulkerBoxBlockEntity shulker)
    {
        if (shulker.Status != ShulkerBoxBlockEntity.AnimationStatus.Closed) return true;
        var facing = state.GetValue(BlockStateProperties.FacingProperty).ToPrimitive();
        var box = Shulker.GetProgressDeltaAabb(1.0f, facing, 0.0f, 0.5f,
            new Vec3(pos.X, pos.Y, pos.Z)).Deflate(1.0e-6);
        for (var x = (int)Math.Floor(box.Min.X); x <= (int)Math.Floor(box.Max.X); x++)
        for (var y = (int)Math.Floor(box.Min.Y); y <= (int)Math.Floor(box.Max.Y); y++)
        for (var z = (int)Math.Floor(box.Min.Z); z <= (int)Math.Floor(box.Max.Z); z++)
        {
            var cell = new BlockPos(x, y, z);
            if (cell == pos) continue;
            if (level.GetBlockState(cell) is not { } blockState) continue;
            if (blockState.Owner is BlockBehaviour behaviour
                && !behaviour.GetCollisionShape(blockState, EmptyBlockGetter.Instance, cell, CollisionContext.Empty).IsEmpty)
                return false;
        }
        return true;
    }

    //GetStateForPlacement the box faces the clicked face, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
        => DefaultBlockState.SetValue(BlockStateProperties.FacingProperty, face.ToState());

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection)
        => GetStateForPlacement(level, pos, face, horizontalFacing);

    //GetBlockSupportShape uses a thin plate opposite the facing while the lid is open, maps to vanilla getBlockSupportShape
    public override VoxelShape GetBlockSupportShape(BlockState state, BlockGetter level, BlockPos pos)
        => GetShulker(level, pos) is { IsClosed: false }
            ? OpenSupportShapes[state.GetValue(BlockStateProperties.FacingProperty).ToPrimitive().Opposite]
            : Shapes.Block();

    //GetShape the moving lid bounding box, maps to vanilla getShape; the closed fallback is a full block
    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => GetShulker(level, pos) is { } shulker
            ? Shapes.Create(shulker.GetBoundingBox(state))
            : Shapes.Block();

    private static ShulkerBoxBlockEntity? GetShulker(BlockGetter level, BlockPos pos)
        => level is ServerLevel serverLevel ? serverLevel.GetBlockEntity<ShulkerBoxBlockEntity>(pos) : null;

    //AffectNeighborsAfterRemoval notifies neighbours so comparators recompute, maps to vanilla affectNeighborsAfterRemoval
    public override void AffectNeighborsAfterRemoval(ServerLevel level, BlockPos pos, BlockState state,
        bool movedByPiston)
        => Containers.UpdateNeighboursAfterDestroy(state, level, pos);

    public override bool HasAnalogOutputSignal => true;

    //GetAnalogOutputSignal comparator reads container fullness, maps to vanilla getAnalogOutputSignal
    public override int GetAnalogOutputSignal(ServerLevel level, BlockPos pos, BlockState state, Direction direction)
        => AbstractContainerMenu.GetRedstoneSignalFromBlockEntity(level.GetBlockEntity<BlockEntity>(pos));

    //Rotate turns the facing with the structure rotation, maps to vanilla rotate
    public virtual BlockState Rotate(BlockState state, StructureRotation rotation)
        => state.SetValue(BlockStateProperties.FacingProperty,
            StructureTransforms.Rotate(rotation, state.GetValue(BlockStateProperties.FacingProperty).ToPrimitive()).ToState());

    //Mirror mirrors the facing, maps to vanilla mirror
    public virtual BlockState Mirror(BlockState state, StructureMirror mirror)
        => Rotate(state, StructureTransforms.GetRotation(mirror,
            state.GetValue(BlockStateProperties.FacingProperty).ToPrimitive()));

    //ColorFromName resolves the dye color prefix of a registry name, null for the plain shulker box
    private static DyeColor? ColorFromName(string name)
    {
        const string suffix = "_shulker_box";
        if (name == "shulker_box" || !name.EndsWith(suffix, StringComparison.Ordinal)) return null;
        var prefix = name[..^suffix.Length];
        foreach (var color in DyeColor.Values)
            if (color.Name == prefix) return color;
        return null;
    }
}
