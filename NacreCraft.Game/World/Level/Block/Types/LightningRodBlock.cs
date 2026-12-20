using NacreCraft.Game.Util;
using NacreCraft.Game.World.Level.LevelGen;
using NacreCraft.Game.World.Level.Material;
using NacreCraft.Game.World.Particle;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;
using RegBlock = NacreCraft.Registry.Block;

namespace NacreCraft.Game.World.Level.Block;

//LightningRodBlock lightning rod, maps to vanilla net.minecraft.world.level.block.LightningRodBlock
//A waterloggable rod that channels lightning: a strike powers it for eight ticks, emits a full direct signal toward the
//facing direction and triggers a spark level event; it also sparks during thunderstorms on the world surface
public class LightningRodBlock : RodBlock, SimpleWaterloggedBlock
{
    public static readonly BooleanProperty WaterloggedProperty = BlockStateProperties.Waterlogged;
    public static readonly BooleanProperty PoweredProperty = BlockStateProperties.Powered;

    private const int ActivationTicks = 8;
    public const int Range = 128;

    public LightningRodBlock(string name) : base(name) { }

    //Vanilla lightning rods have hardness 3 and need the correct tool
    public override float DestroySpeed => 3.0f;
    public override bool RequiresCorrectToolForDrops => true;

    //Properties states follow facing|powered|waterlogged in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["facing"] = FacingProperty,
        ["powered"] = PoweredProperty,
        ["waterlogged"] = WaterloggedProperty,
    };

    //Default state faces up, is unpowered and dry, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState()
            .SetValue(FacingProperty, NacreCraft.Registry.Enums.Direction.up)
            .SetValue(WaterloggedProperty, false)
            .SetValue(PoweredProperty, false);

    //GetStateForPlacement faces the clicked face and picks up replaced water, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection)
        => DefaultBlockState
            .SetValue(FacingProperty, face.ToState())
            .SetValue(WaterloggedProperty, level.GetFluidState(pos).Is(Fluids.Water));

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
        => GetStateForPlacement(level, pos, face, horizontalFacing, horizontalFacing);

    //UpdateShape reschedules the water tick while waterlogged, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (state.GetValue(WaterloggedProperty))
            level.ScheduleTick(pos, Fluids.Water, Fluids.Water.GetTickDelay(level));
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //GetFluidState a waterlogged rod holds a water source without the falling flag, maps to vanilla getFluidState
    public override FluidState GetFluidState(BlockState state)
        => state.GetValue(WaterloggedProperty) ? Fluids.Water.GetSourceState(false) : base.GetFluidState(state);

    //OwnSignal returns 15 while powered, maps to vanilla ownSignal
    public override int OwnSignal(ServerLevel level, BlockPos pos, BlockState state)
        => state.GetValue(PoweredProperty) ? 15 : 0;

    //GetDirectSignal outputs 15 only toward the facing direction while powered, maps to vanilla getDirectSignal
    public override int GetDirectSignal(ServerLevel level, BlockPos pos, BlockState state, Direction direction)
        => state.GetValue(PoweredProperty) && state.GetValue(FacingProperty).ToPrimitive() == direction ? 15 : 0;

    //IsSignalSource rods are redstone signal sources, maps to vanilla isSignalSource
    public override bool IsSignalSource => true;

    //OnLightningStrike powers the rod for eight ticks, updates neighbours and broadcasts the spark event, maps to vanilla onLightningStrike
    public void OnLightningStrike(BlockState state, ServerLevel level, BlockPos pos)
    {
        level.SetBlock(pos, state.SetValue(PoweredProperty, true),
            BlockUpdateFlags.Neighbours | BlockUpdateFlags.Clients);
        UpdateNeighbours(state, level, pos);
        level.ScheduleTick(pos, this, ActivationTicks);
        var axis = state.GetValue(FacingProperty).ToPrimitive().AxisValue;
        level.LevelEvent(LevelEvent.ParticlesElectricSpark, pos, (int)axis);
    }

    //UpdateNeighbours notifies all neighbors of the rod so the direct signal flip is observed, maps to vanilla updateNeighbors
    private void UpdateNeighbours(BlockState state, ServerLevel level, BlockPos pos)
    {
        level.UpdateNeighborsAt(pos, this);
    }

    //Tick turns the rod off after the eight activation ticks, maps to vanilla tick
    public override void Tick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        level.SetBlock(pos, state.SetValue(PoweredProperty, false),
            BlockUpdateFlags.Neighbours | BlockUpdateFlags.Clients);
        UpdateNeighbours(state, level, pos);
    }

    //AffectNeighborsAfterRemoval notifies the front neighbor when a powered rod is removed, maps to vanilla affectNeighborsAfterRemoval
    public override void AffectNeighborsAfterRemoval(ServerLevel level, BlockPos pos, BlockState state,
        bool movedByPiston)
    {
        if (state.GetValue(PoweredProperty)) UpdateNeighbours(state, level, pos);
    }

    //OnPlace reschedules the turn-off tick when a still-powered rod is placed without a pending tick, maps to vanilla onPlace
    public override void OnPlace(ServerLevel level, BlockPos pos, BlockState state, BlockState oldState,
        bool movedByPiston)
    {
        if (state.Is(oldState.Owner)) return;
        if (state.GetValue(PoweredProperty) && !level.HasScheduledTick(pos, this))
            level.ScheduleTick(pos, this, ActivationTicks);
    }

    //AnimateTick emits electric sparks while thundering and the rod sits on the world surface, maps to vanilla animateTick
    //NC has no client tick callback; this method carries the server-side particle broadcast for callers that tick blocks
    public override void AnimateTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (!level.IsThundering) return;
        if (random.NextInt(200) > level.GameTime % 200) return;
        if (pos.Y != level.GetHeight(NacreCraft.Registry.Heightmap.Types.WorldSurface, pos.X, pos.Z) - 1) return;
        if (ParticleTypes.Find(Identifier.WithDefaultNamespace("electric_spark")) is not SimpleParticleType spark) return;
        var axis = state.GetValue(FacingProperty).ToPrimitive().AxisValue;
        ParticleUtils.SpawnParticlesAlongAxis(axis, level, pos, 0.125, spark.Options, UniformInt.Of(1, 2));
    }
}
