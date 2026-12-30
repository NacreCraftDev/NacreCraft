using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Effect;
using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Entity.Ai.Target;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Loot;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Util;

namespace NacreCraft.Game.World.Entity.Monster;

//Creeper a monster that swells and explodes, maps to vanilla net.minecraft.world.entity.monster.Creeper
//Lingering effect clouds, sounds and lightning powering are wired; the cat/ocelot avoidance is not
public class Creeper : Monster
{
    //Vanilla 26.2 Creeper metadata ids follow the global Entity/LivingEntity/Mob allocation: swell dir is INT at 16
    private static readonly EntityDataAccessor<int> DataSwellDir = new(16, EntityDataSerializers.IntId);
    private static readonly EntityDataAccessor<bool> DataPowered = new(17, EntityDataSerializers.BooleanId);
    private static readonly EntityDataAccessor<bool> DataIgnited = new(18, EntityDataSerializers.BooleanId);

    private int _oldSwell;
    private int _swell;
    private int _maxSwell = 30;
    private int _explosionRadius = 3;

    public Creeper(EntityType<object> type) : base(type)
    {
        SyncedData.Define(DataSwellDir, -1);
        SyncedData.Define(DataPowered, false);
        SyncedData.Define(DataIgnited, false);
    }

    protected override void RegisterGoals()
    {
        GoalSelector.AddGoal(1, new FloatGoal(this));
        GoalSelector.AddGoal(2, new SwellGoal(this));
        GoalSelector.AddGoal(4, new MeleeAttackGoal(this, 1.0, false));
        GoalSelector.AddGoal(5, new WaterAvoidingRandomStrollGoal(this, 0.8));
        GoalSelector.AddGoal(6, new LookAtPlayerGoal(this, typeof(Player), 8.0f));
        GoalSelector.AddGoal(6, new RandomLookAroundGoal(this));
        TargetSelector.AddGoal(1, new NearestAttackableTargetGoal(this, typeof(Player), true));
        TargetSelector.AddGoal(2, new HurtByTargetGoal(this));
    }

    public bool IsPowered() => SyncedData.Get(DataPowered);

    public void SetPowered(bool powered) => SyncedData.Set(DataPowered, powered);

    public bool IsIgnited() => SyncedData.Get(DataIgnited);

    public void Ignite() => SyncedData.Set(DataIgnited, true);

    public int GetSwellDir() => SyncedData.Get(DataSwellDir);

    public void SetSwellDir(int direction) => SyncedData.Set(DataSwellDir, direction);

    public float GetSwelling(float partialTick)
        => Mth.Lerp(partialTick, _oldSwell, _swell) / (_maxSwell - 2);

    public override void Tick()
    {
        if (!IsDeadOrDying)
        {
            _oldSwell = _swell;
            if (IsIgnited()) SetSwellDir(1);
            var direction = GetSwellDir();
            if (direction > 0 && _swell == 0) PlaySound(SoundEvents.CreeperPrimed, 1f, 0.5f);
            _swell += direction;
            if (_swell < 0) _swell = 0;
            if (_swell >= _maxSwell)
            {
                _swell = _maxSwell;
                ExplodeCreeper();
            }
        }
        base.Tick();
    }

    public override bool CauseFallDamage(double fallDistance, float damageModifier)
    {
        var damaged = base.CauseFallDamage(fallDistance, damageModifier);
        _swell += (int)(fallDistance * 1.5);
        if (_swell > _maxSwell - 5) _swell = _maxSwell - 5;
        return damaged;
    }

    public override void ThunderHit(ServerLevel level, LightningBolt lightningBolt)
    {
        base.ThunderHit(level, lightningBolt);
        SetPowered(true);
    }

    public override bool DoHurtTarget(ServerLevel level, LivingEntity target) => true;

    public override bool KilledEntity(ServerLevel level, LivingEntity entity,
        NacreCraft.Game.World.Damage.DamageSource source)
    {
        if (IsPowered())
            entity.DropFromLootTable(level, BuiltInLootTables.ChargedCreeper, source,
                stack => SpawnAtLocation(level, stack));
        return base.KilledEntity(level, entity, source);
    }

    public override SoundEvent? GetHurtSound(NacreCraft.Game.World.Damage.DamageSource source) => SoundEvents.CreeperHurt;

    public override SoundEvent? GetDeathSound() => SoundEvents.CreeperDeath;

    public override InteractionResult MobInteract(Player player, NacreCraft.Game.Network.Protocol.Game.InteractionHand hand)
    {
        var stack = player.GetItemInHand(hand);
        if (IsItem(stack, "flint_and_steel") || IsItem(stack, "fire_charge"))
        {
            if (Level is ServerLevel)
            {
                Ignite();
                if (!stack.IsEmpty()) stack.Shrink(1);
            }
            return InteractionResult.Success;
        }
        return base.MobInteract(player, hand);
    }

    private void ExplodeCreeper()
    {
        if (Level is not ServerLevel level) return;
        var multiplier = IsPowered() ? 2.0f : 1.0f;
        PlaySound(SoundEvents.GenericExplode, 4f, 1f);
        var interaction = level.GameRules?.GetBool(GameRules.MobGriefing) == false
            ? BlockInteraction.Keep
            : BlockInteraction.Destroy;
        new ServerExplosion(level, this, null, null, Pos, _explosionRadius * multiplier, false, interaction).Explode();
        SpawnLingeringCloud(level);
        Discard();
    }

    //SpawnLingeringCloud leaves a cloud carrying the creeper's active effects, maps to vanilla spawnLingeringCloud
    private void SpawnLingeringCloud(ServerLevel level)
    {
        if (!GetActiveEffects().Any()) return;
        var cloud = new AreaEffectCloud(level, Pos.X, Pos.Y, Pos.Z);
        cloud.SetRadius(2.5f);
        cloud.SetRadiusOnUse(-0.5f);
        cloud.SetWaitTime(10);
        cloud.SetDuration(300);
        cloud.SetPotionDurationScale(0.25f);
        cloud.SetRadiusPerTick(-cloud.GetRadius() / cloud.GetDuration());
        foreach (var effect in GetActiveEffects()) cloud.AddEffect(new MobEffectInstance(effect));
        level.AddEntity(cloud);
    }

    private static bool IsItem(ItemStack stack, string id)
        => !stack.IsEmpty() && stack.GetItem().Id == Identifier.WithDefaultNamespace(id);

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        tag.PutBoolean("powered", IsPowered());
        tag.PutShort("Fuse", (short)_maxSwell);
        tag.PutByte("ExplosionRadius", (byte)_explosionRadius);
        tag.PutBoolean("ignited", IsIgnited());
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        SyncedData.Set(DataPowered, tag.GetBooleanOr("powered", false));
        _maxSwell = tag.GetShort("Fuse") is { } fuse ? fuse.Value : 30;
        _explosionRadius = tag.GetByteOr("ExplosionRadius", (byte)3);
        if (tag.GetBooleanOr("ignited", false)) Ignite();
    }
}
