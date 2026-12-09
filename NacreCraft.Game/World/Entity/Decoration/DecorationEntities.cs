using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Decoration;

//LeashFenceKnotEntity a fence knot holding leads, maps to vanilla net.minecraft.world.entity.decoration.LeashFenceKnotEntity
//The leashable scan and knot lookup are left to the leash layer; the knot position and item drop are ported
public sealed class LeashFenceKnotEntity : BlockAttachedEntity
{
    private readonly EntityType<object> _type;

    public LeashFenceKnotEntity(EntityType<object> type, BlockPos pos) : base(pos)
    {
        _type = type;
        RecalculateBoundingBox();
    }

    public override Identifier Id => _type.Id;

    public override EntityType<object>? Type => _type;

    public override bool IsPickable => true;

    protected override void RecalculateBoundingBox()
        => Pos = new Vec3(AttachedPos.X + 0.5, AttachedPos.Y + 0.5, AttachedPos.Z + 0.5);

    public override bool Survives() => true;

    public override void DropItem(ServerLevel level, NacreCraft.Registry.Entity? causedBy)
    {
        var lead = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("lead"));
        if (lead is null) return;
        level.AddEntity(new ItemEntity(EntityTypes.ITEM, Pos.X, Pos.Y, Pos.Z,
            new ItemStack(lead.BuiltInRegistryHolder, 1, DataComponentPatch.Empty)));
    }

    public static LeashFenceKnotEntity? GetKnot(ServerLevel level, BlockPos pos)
        => level.GetEntitiesOfClass<LeashFenceKnotEntity>(
                new AABB(pos.X, pos.Y, pos.Z, pos.X + 1, pos.Y + 1, pos.Z + 1))
            .FirstOrDefault();

    public static LeashFenceKnotEntity CreateKnot(ServerLevel level, BlockPos pos)
    {
        var knot = new LeashFenceKnotEntity(EntityTypes.LEASH_KNOT, pos) { Level = level };
        level.AddEntity(knot);
        return knot;
    }
}

//ArmorStand an armor stand, maps to the body/pose half of vanilla net.minecraft.world.entity.decoration.ArmorStand
//Equipment interaction and poses are not ported; dimensions and flags are stored
public sealed class ArmorStand : LivingEntity
{
    private readonly EntityType<object> _type;
    private ResolvableProfile? _profile;

    public ArmorStand(EntityType<object> type) => _type = type;

    public ArmorStand(EntityType<object> type, double x, double y, double z) : this(type)
        => Pos = new Vec3(x, y, z);

    public override Identifier Id => _type.Id;

    public override EntityType<object>? Type => _type;

    public bool IsSmall { get; private set; }
    public bool ShowArms { get; private set; }
    public bool IsHidden { get; private set; }
    public bool IsInvisible { get; private set; }
    public bool ShowBasePlate { get; private set; } = true;

    public override double Width => IsSmall ? 0.5 : 0.5;
    public override double Height => IsSmall ? 0.9875 : 1.975;

    public void SetSmall(bool small) => IsSmall = small;
    public void SetShowArms(bool show) => ShowArms = show;
    public void SetHidden(bool hidden) => IsHidden = hidden;
    public void SetInvisible(bool invisible) => IsInvisible = invisible;
    public void SetShowBasePlate(bool show) => ShowBasePlate = show;

    public override bool CanBeHitByProjectile => true;

    public override void Tick()
    {
        TickBase();
    }
}

//Mannequin a player-like mannequin, maps to vanilla net.minecraft.world.entity.decoration.Mannequin
//Only the profile and basic dimensions are stored; pose/equipment follow the Avatar base in a later pass
public sealed class Mannequin : Avatar
{
    private readonly EntityType<object> _type;
    private readonly ResolvableProfile _profile;

    public Mannequin(EntityType<object> type, ResolvableProfile profile)
    {
        _type = type;
        _profile = profile;
    }

    public override Identifier Id => _type.Id;

    public override EntityType<object>? Type => _type;

    public override ResolvableProfile GetProfile() => _profile;

    public override void Tick()
    {
        TickBase();
    }
}
