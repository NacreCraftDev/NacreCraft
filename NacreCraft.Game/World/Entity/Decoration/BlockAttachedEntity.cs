using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Game.World.Level.LevelGen.Placement;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Decoration;

//BlockAttachedEntity an entity pinned to a block cell, maps to vanilla net.minecraft.world.entity.decoration.BlockAttachedEntity
//Carries the attached block position, the periodic survival check, hurt/drop rules, push removal and block_pos persistence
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
        Remove(NacreCraft.Registry.RemovalReason.DISCARDED);
        DropItem(level, null);
    }

    public virtual void Kill(ServerLevel level) => Remove(NacreCraft.Registry.RemovalReason.KILLED);

    protected bool IsInvulnerableToBase(DamageSource source)
        => IsRemoved
           || (Invulnerable && !source.Is(DamageTypeTags.BYPASSES_INVULNERABILITY) && !source.IsCreativePlayer())
           || (source.Is(DamageTypeTags.IS_FIRE) && IsFireImmune)
           || (source.Is(DamageTypeTags.IS_FALL) && Type is { } type
               && BuiltInRegistries.ENTITY_TYPE.Get(EntityTypeTags.FALL_DAMAGE_IMMUNE)?.Contains(
                   BuiltInRegistries.ENTITY_TYPE.WrapAsHolder(type)) == true);

    public override bool SkipAttackInteraction(NacreCraft.Registry.Entity? source)
    {
        if (source is not Player player) return false;
        if (!player.Abilities.MayBuild) return true;
        if (Level is not ServerLevel level) return false;
        return HurtServer(level, new DamageSources(BuiltInRegistries.DAMAGE_TYPE).PlayerAttack(player), 0f);
    }

    public virtual bool HurtServer(ServerLevel level, DamageSource source, float amount)
    {
        if (IsInvulnerableToBase(source)) return false;
        if (level.GameRules?.GetBool(GameRules.MobGriefing) == false && source.CausingEntity is Mob)
            return false;
        if (IsRemoved) return true;
        Kill(level);
        MarkHurt();
        DropItem(level, source.CausingEntity);
        return true;
    }

    public override bool IgnoreExplosion(IExplosion explosion)
    {
        var direct = explosion.DirectSourceEntity;
        if ((direct is null || !direct.IsInWater) && explosion.ShouldAffectBlocklikeEntities)
            return base.IgnoreExplosion(explosion);
        return true;
    }

    public override void Move(Vec3 delta)
    {
        if (Level is ServerLevel level && !IsRemoved && delta.LengthSqr() > 0.0)
        {
            Kill(level);
            DropItem(level, null);
        }
    }

    public override void Push(Vec3 impulse)
    {
        if (Level is ServerLevel level && !IsRemoved && impulse.LengthSqr() > 0.0)
        {
            Kill(level);
            DropItem(level, null);
        }
    }

    public void ThunderHit(ServerLevel level, LightningBolt lightningBolt)
    {
    }

    public void RefreshDimensions()
    {
    }

    protected override void AddAdditionalSaveData(NacreCraft.Nbt.CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        tag.Store("block_pos", BlockPosCodec.Instance, AttachedPos);
    }

    protected override void ReadAdditionalSaveData(NacreCraft.Nbt.CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        var stored = tag.Read("block_pos", BlockPosCodec.Instance);
        if (stored.IsPresent)
        {
            AttachedPos = stored.Get();
            RecalculateBoundingBox();
        }
    }
}
