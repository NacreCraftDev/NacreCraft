using NacreCraft.Game.Util;
using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Particle;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Level.Block;

//FallingBlock falling block base, maps to vanilla net.minecraft.world.level.block.FallingBlock
//Schedules a tick on placement and neighbor changes; when the cell below is free it spawns a falling block entity
public class FallingBlock : BlockBehaviour, Fallable
{
    //DefaultDelayAfterPlace ticks between placement and the first fall check, maps to vanilla getDelayAfterPlace
    private const int DefaultDelayAfterPlace = 2;

    private readonly string _name;

    public FallingBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Name registry path of this block, used by subclasses for dust color and behavior selection
    protected string Name => _name;

    //DestroySpeed sand and concrete powder hardness 0.5, gravel 0.6, maps to vanilla strength
    public override float DestroySpeed => _name == "gravel" ? 0.6f : 0.5f;

    //OnPlace schedules the fall check, maps to vanilla onPlace
    public override void OnPlace(ServerLevel level, BlockPos pos, BlockState state, BlockState oldState,
        bool movedByPiston)
        => level.ScheduleTick(pos, this, GetDelayAfterPlace());

    //UpdateShape schedules the fall check whenever a neighbor changes, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        level.ScheduleTick(pos, this, GetDelayAfterPlace());
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //Tick spawns a falling block entity when the cell below is free, maps to vanilla tick
    public override void Tick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (pos.Y < level.MinBuildHeight) return;
        var belowState = level.GetBlockState(pos.Offset(Direction.Down));
        if (belowState is not { } below || !IsFree(below)) return;
        var entity = FallingBlockEntity.Fall(level, pos, state);
        Falling(entity);
    }

    //Falling hook after the falling block entity is created, maps to vanilla falling
    protected virtual void Falling(FallingBlockEntity entity) { }

    //GetDelayAfterPlace delay before the fall check tick, maps to vanilla getDelayAfterPlace
    protected virtual int GetDelayAfterPlace() => DefaultDelayAfterPlace;

    //IsFree whether a cell lets a falling block pass, maps to vanilla isFree
    public static bool IsFree(BlockState state)
        => state.IsAir
           || state.Is(BlockTags.Fire)
           || state.Owner.Id.Path is "fire" or "soul_fire"
           || !state.FluidState.IsEmpty
           || state.Owner is BlockBehaviour { CanBeReplaced: true };

    //AnimateTick spawns occasional falling dust particles below the block, maps to vanilla animateTick
    public override void AnimateTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (random.NextInt(16) != 0) return;
        var belowState = level.GetBlockState(pos.Offset(Direction.Down));
        if (belowState is not { } below || !IsFree(below)) return;
        if (ParticleTypes.Find(Identifier.WithDefaultNamespace("falling_dust")) is not BlockParticleType dustType) return;
        ParticleUtils.SpawnParticleBelow(level, pos, random, new BlockParticleOption(dustType, state));
    }

    //GetDustColor dust particle color, overridden by colored falling blocks and concrete powder, maps to vanilla getDustColor
    public virtual int GetDustColor(BlockState state, BlockGetter level, BlockPos pos) => 0;

    //OnLand default no-op landing hook, maps to vanilla Fallable.onLand
    public virtual void OnLand(ServerLevel level, BlockPos pos, BlockState state, BlockState replacedBlock,
        FallingBlockEntity entity)
    {
    }

    //OnBrokenAfterFall default no-op broken-on-land hook, maps to vanilla Fallable.onBrokenAfterFall
    public virtual void OnBrokenAfterFall(ServerLevel level, BlockPos pos, FallingBlockEntity entity)
    {
    }

    //GetFallDamageSource default falling block damage source, maps to vanilla Fallable.getFallDamageSource
    public virtual DamageSource? GetFallDamageSource(NacreCraft.Registry.Entity entity)
        => new DamageSources(BuiltInRegistries.DAMAGE_TYPE).FallingBlock(entity);
}
