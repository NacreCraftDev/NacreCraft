using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Ai.Behavior;
using NacreCraft.Primitives;

namespace NacreCraft.Game.World.Entity.Ai.Memory;

//WalkTarget a target position plus the speed and distance needed to arrive, maps to vanilla net.minecraft.world.entity.ai.memory.WalkTarget
public sealed class WalkTarget
{
    public WalkTarget(BlockPos target, float speedModifier, int closeEnoughDist)
        : this(new BlockPosTracker(target), speedModifier, closeEnoughDist)
    {
    }

    public WalkTarget(Vec3 target, float speedModifier, int closeEnoughDist)
        : this(new BlockPosTracker(target), speedModifier, closeEnoughDist)
    {
    }

    public WalkTarget(LivingEntity target, float speedModifier, int closeEnoughDist)
        : this(new EntityTracker(target, false), speedModifier, closeEnoughDist)
    {
    }

    public WalkTarget(PositionTracker target, float speedModifier, int closeEnoughDist)
    {
        Target = target;
        SpeedModifier = speedModifier;
        CloseEnoughDist = closeEnoughDist;
    }

    public PositionTracker Target { get; }

    public float SpeedModifier { get; }

    public int CloseEnoughDist { get; }

    public override string ToString() => $"{Target.CurrentPosition()} speed={SpeedModifier} close={CloseEnoughDist}";
}
