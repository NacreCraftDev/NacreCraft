using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity;

//Marker an invisible zero-size positioning entity, maps to vanilla net.minecraft.world.entity.Marker
//Markers are not saved, never sent to clients, take no damage and cannot carry passengers
public sealed class Marker : NacreCraft.Registry.Entity
{
    private readonly EntityType<object> _type;

    public Marker(EntityType<object> type, object? level = null)
    {
        _type = type;
        NoPhysics = true;
        Level = level;
    }

    public override Identifier Id => _type.Id;

    public override EntityType<object>? Type => _type;

    public override void Tick()
    {
    }

    public override bool StartRiding(NacreCraft.Registry.Entity vehicle, bool force = false,
        bool suppressEvents = false) => false;

    public override bool IsPushable => false;

    public override bool IsPickable => false;

    public override bool IsIgnoringBlockTriggers => true;

    public override NacreCraft.Registry.Enums.PushReaction PistonPushReaction
        => NacreCraft.Registry.Enums.PushReaction.ignore;

    public override bool Hurt(float amount, Vec3? knockbackSource = null) => false;

    public bool HurtServer(ServerLevel level, NacreCraft.Game.World.Damage.DamageSource source, float amount)
        => false;

    public void ThunderHit(ServerLevel level, LightningBolt lightningBolt)
    {
    }
}
