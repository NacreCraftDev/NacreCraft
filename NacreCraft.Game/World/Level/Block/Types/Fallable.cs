using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Entity;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//Fallable behavior contract, maps to vanilla net.minecraft.world.level.block.Fallable
//Blocks whose falling entity has special landing, breaking or damage behavior implement this;
//every hook has a default implementation so plain falling blocks need not override anything
public interface Fallable
{
    //OnLand called after a falling block lands at the position, maps to vanilla onLand
    void OnLand(ServerLevel level, BlockPos pos, BlockState state, BlockState replacedBlock,
        FallingBlockEntity entity)
    {
    }

    //OnBrokenAfterFall called when the falling block breaks instead of placing itself, maps to vanilla onBrokenAfterFall
    void OnBrokenAfterFall(ServerLevel level, BlockPos pos, FallingBlockEntity entity)
    {
    }

    //GetFallDamageSource damage source used when the falling block hurts an entity, maps to vanilla getFallDamageSource
    DamageSource? GetFallDamageSource(NacreCraft.Registry.Entity entity)
        => new DamageSources(BuiltInRegistries.DAMAGE_TYPE).FallingBlock(entity);
}
