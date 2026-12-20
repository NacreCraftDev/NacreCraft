using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Vehicle;

//VehicleEntity base of rideable vehicles, maps to vanilla net.minecraft.world.entity.vehicle.VehicleEntity
//Tracks damage/hurt direction, drops its item on destruction; explosion immunity and mob-griefing checks wait for the
//gamerule/explosion layers
public abstract class VehicleEntity(EntityType<object> type) : NacreCraft.Registry.Entity
{
    private readonly EntityType<object> _type = type;

    public override Identifier Id => _type.Id;

    public override EntityType<object>? Type => _type;

    //IsPickable vehicles are selectable by interaction ray traces, maps to vanilla AbstractMinecart/AbstractBoat isPickable
    public override bool IsPickable => true;

    public int HurtTime { get; private set; }
    public int HurtDir { get; private set; } = 1;
    public float Damage { get; private set; }
    public float Health => 40f - Damage;

    protected abstract Item GetDropItem();

    //GetPickResult vehicles are picked as their drop item, maps to vanilla AbstractBoat/AbstractMinecart getPickResult
    public ItemStack GetPickResult() => new(GetDropItem().BuiltInRegistryHolder, 1, DataComponentPatch.Empty);

    //HurtServer accumulates damage and destroys the vehicle past 40, maps to vanilla hurtServer
    public virtual bool HurtServer(ServerLevel level, DamageSource source, float amount)
    {
        if (IsRemoved) return true;
        HurtDir = -HurtDir;
        HurtTime = 10;
        Damage += amount * 10f;
        if (Damage > 40f) Destroy(level);
        return true;
    }

    //Destroy discards the vehicle and drops its item, maps to vanilla destroy
    public void Destroy(ServerLevel level)
    {
        Discard();
        var drop = GetDropItem();
        var stack = new ItemStack(drop.BuiltInRegistryHolder, 1, DataComponentPatch.Empty);
        level.AddEntity(new ItemEntity(EntityTypes.ITEM, Pos.X, Pos.Y, Pos.Z, stack));
    }

    public virtual bool ShouldSourceDestroy(DamageSource source) => false;

    public virtual bool IgnoreExplosion(object? explosion) => false;

    public virtual int GetDimensionChangingDelay() => 10;

    public override void Tick()
    {
        TickBase();
        if (HurtTime > 0) HurtTime--;
    }
}
