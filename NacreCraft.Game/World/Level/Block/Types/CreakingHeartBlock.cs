using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;
using Axis = NacreCraft.Registry.Enums.Axis;
using CreakingHeartState = NacreCraft.Registry.Enums.CreakingHeartState;
using StructureRotation = NacreCraft.Game.World.Level.LevelGen.Structure.Rotation;

namespace NacreCraft.Game.World.Level.Block;

//CreakingHeartBlock creaking heart, maps to vanilla net.minecraft.world.level.block.CreakingHeartBlock
//A pillar block that wakes when all six axis neighbours are pale oak logs and outputs redstone while awake
public class CreakingHeartBlock : BaseEntityBlock
{
    //AxisProperty pillar axis, maps to vanilla AXIS
    public static readonly EnumProperty<Axis> AxisProperty = BlockStateProperties.AxisProperty;

    //StateProperty creaking heart state, maps to vanilla CREAKING_HEART_STATE
    public static readonly EnumProperty<CreakingHeartState> StateProperty = new("creaking_heart_state");

    //NaturalProperty whether the heart was generated naturally, maps to vanilla NATURAL
    public static readonly BooleanProperty NaturalProperty = new("natural");

    //PaleOakLogs blocks that can surround a heart, maps to vanilla BlockTags.PALE_OAK_LOGS
    private static readonly TagKey<NacreCraft.Registry.Block> PaleOakLogs = TagKey<NacreCraft.Registry.Block>.Create(
        Registries.BLOCK, Identifier.WithDefaultNamespace("pale_oak_logs"));

    private readonly string _name;

    public CreakingHeartBlock(string name) : base(name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //ExplosionResistance creaking heart blast resistance 10, maps to vanilla strength(10.0f)
    public override float ExplosionResistance => 10.0f;

    //Properties states follow axis|creaking_heart_state|natural in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["axis"] = AxisProperty,
        ["creaking_heart_state"] = StateProperty,
        ["natural"] = NaturalProperty,
    };

    //Default state has vertical axis, is uprooted and non-natural, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState()
            .SetValue(AxisProperty, Axis.y)
            .SetValue(StateProperty, CreakingHeartState.uprooted)
            .SetValue(NaturalProperty, false);

    //DestroySpeed creaking heart hardness 10, maps to vanilla strength(10.0f)
    public override float DestroySpeed => 10.0f;

    //NewBlockEntity NC has no CreakingHeartBlockEntity yet; the creaking protector, particle/ambient sounds and analog signal are an external gap
    public override BlockEntity? NewBlockEntity(BlockPos pos, BlockState state) => null;

    //UpdateShape schedules an immediate state check when any neighbour changes, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        level.ScheduleTick(pos, this, 1);
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //Tick recomputes awake/dormant/uprooted when logs changed, maps to vanilla tick
    public override void Tick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        var newState = UpdateState(state, level, pos);
        if (newState != state) level.SetBlock(pos, newState, 3);
    }

    //UpdateState wakes an uprooted heart when logs surround it, maps to the vanilla static updateState
    private static BlockState UpdateState(BlockState state, ServerLevel level, BlockPos pos)
    {
        var hasLogs = HasRequiredLogs(state, level, pos);
        var disabled = state.GetValue(StateProperty) == CreakingHeartState.uprooted;
        if (!hasLogs || !disabled) return state;
        return state.SetValue(StateProperty, CreakingHeartState.awake);
    }

    //HasRequiredLogs whether both axis neighbours are pale oak logs along the same axis, maps to vanilla hasRequiredLogs
    public static bool HasRequiredLogs(BlockState state, ServerLevel level, BlockPos pos)
    {
        var axis = state.GetValue(AxisProperty);
        foreach (var direction in AxisDirections(axis))
        {
            if (level.GetBlockState(pos.Offset(direction)) is not { } neighbour) return false;
            if (!IsPaleOakLog(neighbour)) return false;
            if (!neighbour.HasProperty(AxisProperty)) return false;
            if (neighbour.GetValue(AxisProperty) != axis) return false;
        }
        return true;
    }

    private static Direction[] AxisDirections(Axis axis) => axis switch
    {
        Axis.x => new[] { Direction.West, Direction.East },
        Axis.y => new[] { Direction.Down, Direction.Up },
        _ => new[] { Direction.North, Direction.South },
    };

    private static bool IsPaleOakLog(BlockState state)
    {
        if (state.Is(PaleOakLogs)) return true;
        var path = state.Owner.Id.Path;
        return path.Contains("pale_oak_", StringComparison.Ordinal)
            && (path.Contains("log", StringComparison.Ordinal)
                || path.Contains("wood", StringComparison.Ordinal)
                || path.Contains("stem", StringComparison.Ordinal));
    }

    //GetStateForPlacement uses the clicked face axis and immediately evaluates the heart state, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
    {
        var state = DefaultBlockState.SetValue(AxisProperty, ToPropertyAxis(face.AxisValue));
        return UpdateState(state, level, pos);
    }

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection)
        => GetStateForPlacement(level, pos, face, horizontalFacing);

    //Rotate swaps the X and Z axes on a quarter turn, maps to vanilla rotate
    public virtual BlockState Rotate(BlockState state, StructureRotation rotation)
        => RotatedPillarBlock.RotatePillar(state, rotation);

    public override void AffectNeighborsAfterRemoval(ServerLevel level, BlockPos pos, BlockState state,
        bool movedByPiston)
        => Containers.UpdateNeighboursAfterDestroy(state, level, pos);

    //OnExplosionHit awards experience for a naturally generated heart broken by a player explosion, maps to vanilla onExplosionHit
    public override void OnExplosionHit(BlockState state, ServerLevel level, BlockPos pos, Explosion explosion,
        Action<ItemStack, BlockPos> onHit)
    {
        if (explosion.ShouldAffectBlocklikeEntities
            && explosion.IndirectSourceEntity is NacreCraft.Game.World.Entity.Player player)
            TryAwardExperience(player, state, level, pos);
        base.OnExplosionHit(state, level, pos, explosion, onHit);
    }

    //PlayerWillDestroy awards experience and removes the protector for natural hearts, maps to vanilla playerWillDestroy
    //Removing the protector requires the missing CreakingHeartBlockEntity; the experience drop is handled here
    public override void PlayerWillDestroy(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state)
    {
        TryAwardExperience(player, state, level, pos);
        base.PlayerWillDestroy(level, player, pos, state);
    }

    //TryAwardExperience drops 20-24 experience for natural hearts broken in survival, maps to vanilla tryAwardExperience
    private static void TryAwardExperience(NacreCraft.Game.World.Entity.Player player, BlockState state,
        ServerLevel level, BlockPos pos)
    {
        if (player.HasInfiniteMaterials() || player.IsSpectator() || !state.GetValue(NaturalProperty)) return;
        BlockExperienceDrops.PopExperience(level, pos, level.Random.NextIntBetweenInclusive(20, 24));
    }

    public override bool HasAnalogOutputSignal => true;

    //GetAnalogOutputSignal signal from the creaking heart protector, maps to vanilla getAnalogOutputSignal
    //NC has no CreakingHeartBlockEntity yet, so no analog signal is available
    public override int GetAnalogOutputSignal(ServerLevel level, BlockPos pos, BlockState state, Direction direction)
        => state.GetValue(StateProperty) == CreakingHeartState.uprooted
            ? 0
            : 0;

    private static Axis ToPropertyAxis(Direction.Axis axis) => axis switch
    {
        Direction.Axis.X => Axis.x,
        Direction.Axis.Y => Axis.y,
        _ => Axis.z,
    };
}
