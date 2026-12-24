using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity;

//EndCrystal end crystal entity, maps to vanilla net.minecraft.world.entity.boss.enderdragon.EndCrystal
//A pickable block-like entity placed on obsidian or bedrock; hurting it explodes unless the damage was already an explosion
public sealed class EndCrystal : NacreCraft.Registry.Entity
{
    //ExplosionRadius end crystal blast radius, maps to vanilla 6.0f
    public const float ExplosionRadius = 6.0f;

    //DamageSourceFactory builds their unfiltered blast source when no attacker is credited
    private static readonly DamageSources DamageSourceFactory = new(BuiltInRegistries.DAMAGE_TYPE);

    private readonly EntityType<object> _type;
    private bool _showBottom = true;

    public EndCrystal(EntityType<object> type)
    {
        _type = type;
        Time = Random.Shared.Next(100000);
    }

    public EndCrystal(EntityType<object> type, double x, double y, double z) : this(type)
        => SetPos(x, y, z);

    public override Identifier Id => _type.Id;

    public override EntityType<object>? Type => _type;

    //Time animation tick counter, maps to vanilla time
    public int Time { get; private set; }

    //BeamTarget the block the healing beam points at, maps to vanilla beamTarget
    public BlockPos? BeamTarget { get; private set; }

    //ShowBottom whether the bedrock base is shown, maps to vanilla showsBottom
    public bool ShowBottom => _showBottom;

    //BlocksBuilding crystals block block placement like vanilla
    public override bool BlocksBuilding => true;

    public override bool IsPickable => true;

    public void SetBeamTarget(BlockPos? target) => BeamTarget = target;

    public void SetShowBottom(bool showBottom) => _showBottom = showBottom;

    public override void Tick()
    {
        TickBase();
        Time++;
    }

    //Hurt fallback for callers that only have an amount and a source position, maps to the base hurt entry
    public override bool Hurt(float amount, Vec3? knockbackSource = null)
        => Level is ServerLevel level && HurtServer(level, DamageSourceFactory.Generic(), amount);

    //HurtServer explodes and discards the crystal, maps to vanilla EndCrystal.hurtServer
    //A hit that is already an explosion removes the crystal without chaining another blast
    public bool HurtServer(ServerLevel level, DamageSource source, float amount)
    {
        if (IsRemoved) return false;
        if (source.CausingEntity?.Type?.Id.Path == "ender_dragon") return false;
        Discard();
        if (!source.Is(DamageTypeTags.IS_EXPLOSION))
        {
            var blastSource = DamageSourceFactory.Explosion(this, source.CausingEntity);
            new ServerExplosion(level, this, blastSource, null, Pos, ExplosionRadius, false,
                BlockInteraction.Destroy).Explode();
        }
        return true;
    }

    //GetPickResult the crystal is picked as its item, maps to vanilla getPickResult
    public ItemStack GetPickResult()
        => new(BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("end_crystal"))!.BuiltInRegistryHolder, 1,
            DataComponentPatch.Empty);

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        if (BeamTarget is { } target) tag.PutIntArray("beam_target", new[] { target.X, target.Y, target.Z });
        tag.PutBoolean("ShowBottom", _showBottom);
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        if (tag.GetIntArray("beam_target")?.Value is { Length: 3 } target)
            BeamTarget = new BlockPos(target[0], target[1], target[2]);
        _showBottom = tag.GetBooleanOr("ShowBottom", true);
    }
}
