using NacreCraft.Game.World.Damage;
using NacreCraft.Primitives;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Decoration;

//BlockAttachedEntity an entity pinned to a block cell, maps to vanilla net.minecraft.world.entity.decoration.BlockAttachedEntity
//The periodic survival check and hurt/drop path are ported; exact bounding-box/collision rules are simplified
public abstract class BlockAttachedEntity : NacreCraft.Registry.Entity
{
    private int _checkInterval;

    protected BlockAttachedEntity(BlockPos attachedPos) => AttachedPos = attachedPos;

    public BlockPos AttachedPos { get; protected set; }

    protected abstract void RecalculateBoundingBox();

    public abstract bool Survives();

    public abstract void DropItem(ServerLevel level, NacreCraft.Registry.Entity? causedBy);

    public override bool IsPickable => true;

    public override void Tick()
    {
        TickBase();
        if (Level is not ServerLevel level) return;
        if (++_checkInterval != 100) return;
        _checkInterval = 0;
        if (IsRemoved || Survives()) return;
        Discard();
        DropItem(level, null);
    }

    public virtual bool HurtServer(ServerLevel level, DamageSource source, float amount)
    {
        if (IsRemoved) return true;
        Discard();
        DropItem(level, null);
        return true;
    }
}
