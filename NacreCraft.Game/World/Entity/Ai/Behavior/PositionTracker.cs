using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Primitives;

namespace NacreCraft.Game.World.Entity.Ai.Behavior;

//PositionTracker a moving position a brain can look at or walk toward, maps to vanilla net.minecraft.world.entity.ai.behavior.PositionTracker
public interface PositionTracker
{
    //CurrentPosition the tracked position, maps to vanilla currentPosition
    Vec3 CurrentPosition();

    //CurrentBlockPosition the block cell of the tracked position, maps to vanilla currentBlockPosition
    BlockPos CurrentBlockPosition();

    //IsVisibleBy whether the tracked position is currently visible from the entity, maps to vanilla isVisibleBy
    bool IsVisibleBy(LivingEntity entity);
}

//BlockPosTracker a fixed block position tracker, maps to vanilla net.minecraft.world.entity.ai.behavior.BlockPosTracker
public sealed class BlockPosTracker : PositionTracker
{
    private readonly BlockPos _blockPos;
    private readonly Vec3 _centerPosition;

    public BlockPosTracker(BlockPos pos)
    {
        _blockPos = pos;
        _centerPosition = Vec3.AtCenterOf(pos);
    }

    public BlockPosTracker(Vec3 vec)
    {
        _blockPos = new BlockPos((int)Math.Floor(vec.X), (int)Math.Floor(vec.Y), (int)Math.Floor(vec.Z));
        _centerPosition = vec;
    }

    public BlockPos Pos => _blockPos;

    public Vec3 CurrentPosition() => _centerPosition;

    public BlockPos CurrentBlockPosition() => _blockPos;

    public bool IsVisibleBy(LivingEntity entity) => true;
}

//EntityTracker an entity position tracker, maps to vanilla net.minecraft.world.entity.ai.behavior.EntityTracker
public sealed class EntityTracker : PositionTracker
{
    private readonly bool _trackEyeHeight;
    private readonly bool _targetEyeHeight;

    public EntityTracker(NacreCraft.Registry.Entity entity, bool trackEyeHeight) : this(entity, trackEyeHeight, false)
    {
    }

    public EntityTracker(NacreCraft.Registry.Entity entity, bool trackEyeHeight, bool targetEyeHeight)
    {
        Entity = entity;
        _trackEyeHeight = trackEyeHeight;
        _targetEyeHeight = targetEyeHeight;
    }

    public NacreCraft.Registry.Entity Entity { get; }

    public Vec3 CurrentPosition()
        => _trackEyeHeight ? Entity.Pos.Add(0, Entity.EyeHeight, 0) : Entity.Pos;

    public BlockPos CurrentBlockPosition()
    {
        if (!_targetEyeHeight) return Entity.BlockPosition();
        var eye = Entity.GetEyePosition();
        return new BlockPos((int)Math.Floor(eye.X), (int)Math.Floor(eye.Y), (int)Math.Floor(eye.Z));
    }

    public bool IsVisibleBy(LivingEntity viewer)
    {
        if (Entity is not LivingEntity living) return true;
        if (!living.IsAlive()) return false;
        var brain = viewer.GetBrainOrNull();
        if (brain is null) return false;
        var memory = brain.GetMemory(MemoryModuleType.NearestVisibleLivingEntities);
        return memory.IsPresent && memory.Get().Contains(living);
    }

    //GetEntity the tracked entity, a convenience over reading the property
    public NacreCraft.Registry.Entity GetEntity() => Entity;
}
