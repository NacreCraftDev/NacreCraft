using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Level;
using NacreCraft.Storage;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;
using MemoryStatus = NacreCraft.Game.World.Entity.Ai.Memory.MemoryStatus;

namespace NacreCraft.Game.World.Entity.Ai.Behavior;

//Swim makes a mob jump while submerged so it rises to the surface, maps to vanilla net.minecraft.world.entity.ai.behavior.Swim
public sealed class Swim<T> : Behavior<T> where T : Mob
{
    private readonly float _chance;

    public Swim(float chance) : base(new Dictionary<MemoryModuleType, MemoryStatus>())
        => _chance = chance;

    //ShouldSwim whether the mob is deep enough in water or in lava to need swimming, maps to vanilla Swim.shouldSwim
    public static bool ShouldSwim(T mob)
        => mob.IsInWater && mob.GetFluidHeight(FluidTags.Water) > mob.GetFluidJumpThreshold() || mob.IsInLava;

    protected override bool CheckExtraStartConditionsTyped(ServerLevel level, T body) => ShouldSwim(body);

    protected override bool CanStillUseTyped(ServerLevel level, T body, long timestamp) => ShouldSwim(body);

    protected override void TickTyped(ServerLevel level, T body, long timestamp)
    {
        if (body.GetRandom().NextFloat() < _chance)
            body.GetJumpControl().Jump();
    }
}
