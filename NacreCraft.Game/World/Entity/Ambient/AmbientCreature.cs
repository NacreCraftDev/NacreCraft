using NacreCraft.Registry;

namespace NacreCraft.Game.World.Entity.Ambient;

//AmbientCreature base of ambient mobs such as bats, maps to vanilla net.minecraft.world.entity.ambient.AmbientCreature
public abstract class AmbientCreature : Mob
{
    protected AmbientCreature(EntityType<object> type) : base(type)
    {
    }

    //CanBeLeashed ambient creatures cannot be leashed, maps to vanilla Mob.canBeLeashed override
    public override bool CanBeLeashed() => false;
}
