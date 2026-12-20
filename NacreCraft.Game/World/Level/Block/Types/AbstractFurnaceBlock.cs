using NacreCraft.Game.Server;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using StructureMirror = NacreCraft.Game.World.Level.LevelGen.Structure.Mirror;
using StructureRotation = NacreCraft.Game.World.Level.LevelGen.Structure.Rotation;
using StructureTransforms = NacreCraft.Game.World.Level.LevelGen.Structure.StructureTransforms;

namespace NacreCraft.Game.World.Level.Block;

//AbstractFurnaceBlock block type, maps to vanilla net.minecraft.world.level.block.AbstractFurnaceBlock
//Shared smelting block behavior: horizontal facing plus lit state, opening the block entity menu, comparator output and neighbour updates
public class AbstractFurnaceBlock : BaseEntityBlock
{
    //FacingProperty horizontal facing of the furnace, maps to vanilla FACING
    public static readonly EnumProperty<NacreCraft.Registry.Enums.Direction> FacingProperty =
        BlockStateProperties.HorizontalFacing;

    //LitProperty whether the furnace is currently burning, maps to vanilla LIT
    public static readonly BooleanProperty LitProperty = BlockStateProperties.Lit;

    private readonly string _name;

    public AbstractFurnaceBlock(string name) : base(name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //ExplosionResistance furnace blast resistance 3.5, maps to vanilla strength(3.5f)
    public override float ExplosionResistance => 3.5f;

    //Properties states follow facing|lit in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["facing"] = FacingProperty,
        ["lit"] = LitProperty,
    };

    //Default state faces north and is unlit, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState()
            .SetValue(FacingProperty, NacreCraft.Registry.Enums.Direction.north)
            .SetValue(LitProperty, false);

    //DestroySpeed furnace hardness 3.5, maps to vanilla strength(3.5f)
    public override float DestroySpeed => 3.5f;

    //RequiresCorrectToolForDrops furnaces need a pickaxe to drop, maps to vanilla requiresCorrectToolForDrops
    public override bool RequiresCorrectToolForDrops => true;

    //GetLightEmission a burning furnace emits light level 13, maps to vanilla litBlockEmission(13)
    public override int GetLightEmission(BlockState state) => state.GetValue(LitProperty) ? 13 : 0;

    //NewBlockEntity builds the matching furnace entity for the registry name, maps to each concrete subclass newBlockEntity
    public override BlockEntity? NewBlockEntity(BlockPos pos, BlockState state) => _name switch
    {
        "blast_furnace" => new BlastFurnaceBlockEntity(pos),
        "smoker" => new SmokerBlockEntity(pos),
        _ => new FurnaceBlockEntity(pos),
    };

    //UseOn right-click opens the smelting screen, maps to vanilla useWithoutItem
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state, Direction face)
    {
        OpenContainer(level, pos, player);
        return true;
    }

    //OpenContainer opens the block entity menu when present, maps to the abstract openContainer of vanilla
    protected virtual void OpenContainer(ServerLevel level, BlockPos pos, ServerPlayer player)
    {
        if (level.GetBlockEntity<AbstractFurnaceBlockEntity>(pos) is { } furnace)
            player.OpenMenu(furnace);
    }

    //GetStateForPlacement the furnace faces opposite the player's horizontal facing, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
        => DefaultBlockState
            .SetValue(FacingProperty, horizontalFacing.Opposite.ToState())
            .SetValue(LitProperty, false);

    //GetStateForPlacement five-direction overload used by the placement pipeline
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection)
        => GetStateForPlacement(level, pos, face, horizontalFacing);

    //AffectNeighborsAfterRemoval notifies neighbours so comparators recompute, maps to vanilla affectNeighborsAfterRemoval
    public override void AffectNeighborsAfterRemoval(ServerLevel level, BlockPos pos, BlockState state,
        bool movedByPiston)
        => Containers.UpdateNeighboursAfterDestroy(state, level, pos);

    public override bool HasAnalogOutputSignal => true;

    //GetAnalogOutputSignal comparator reads the container fullness, maps to vanilla getAnalogOutputSignal
    public override int GetAnalogOutputSignal(ServerLevel level, BlockPos pos, BlockState state, Direction direction)
        => AbstractContainerMenu.GetRedstoneSignalFromBlockEntity(level.GetBlockEntity<BlockEntity>(pos));

    //Rotate turns the facing with the structure rotation, maps to vanilla rotate
    public virtual BlockState Rotate(BlockState state, StructureRotation rotation)
        => state.SetValue(FacingProperty,
            StructureTransforms.Rotate(rotation, state.GetValue(FacingProperty).ToPrimitive()).ToState());

    //Mirror mirrors the facing, maps to vanilla mirror
    public virtual BlockState Mirror(BlockState state, StructureMirror mirror)
        => Rotate(state, StructureTransforms.GetRotation(mirror, state.GetValue(FacingProperty).ToPrimitive()));

    //CreateFurnaceTicker creates the server ticker for a furnace when the actual type matches the expected one, maps to vanilla createFurnaceTicker
    //NC ticks block entities centrally, but the vanilla-shaped factory is kept for callers that dispatch through it
    public static BlockEntityTicker<T>? CreateFurnaceTicker<T>(ServerLevel level, BlockEntityType actualType,
        BlockEntityType expectedType) where T : BlockEntity
        => CreateTickerHelper<T>(actualType, expectedType,
            (_, _, _, entity) =>
            {
                if (entity is AbstractFurnaceBlockEntity furnace) furnace.Tick();
            });
}
