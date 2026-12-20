using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Entity.Ai.Target;
using NacreCraft.Game.World.Entity.Animal;
using NacreCraft.Game.World.Entity.Monster;
using NacreCraft.Game.World.Entity.Monster.Illager;
using NacreCraft.Game.World.Entity.Monster.Zombie;
using NacreCraft.Game.World.Entity.Npc.WanderingTrader;
using NacreCraft.Game.World.Items;
using NacreCraft.Nbt;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Animal.Equine;

//TraderLlama the leashed llama that escorts a wandering trader, maps to vanilla net.minecraft.world.entity.animal.equine.TraderLlama
//NC has no separate Llama/AbstractHorse layer yet, so the trader-specific llama is implemented directly on Animal; taming/chest/caravan riding remain out of scope
public class TraderLlama : Animal, Leashable
{
    public const int DefaultDespawnDelay = 47999;

    private int _despawnDelay = DefaultDespawnDelay;

    public TraderLlama(EntityType<object> type) : base(type)
    {
    }

    public virtual bool IsTraderLlama() => true;

    protected override void RegisterGoals()
    {
        GoalSelector.AddGoal(0, new FloatGoal(this));
        GoalSelector.AddGoal(1, new PanicGoal(this, 2.0));
        TargetSelector.AddGoal(1, new TraderLlamaDefendWanderingTraderGoal(this));
        TargetSelector.AddGoal(2, new NearestAttackableTargetGoal(this, typeof(Zombie), 10, true, false,
            (target, level) => target is not ZombifiedPiglin));
        TargetSelector.AddGoal(2, new NearestAttackableTargetGoal(this, typeof(AbstractIllager), true));
    }

    public override bool IsFood(ItemStack stack) => stack.Is(ItemTags.LlamaFood);

    public override AgeableMob? GetBreedOffspring(ServerLevel level, AgeableMob partner)
    {
        if (EntityTypes.TRADER_LLAMA.Create(level) is not TraderLlama baby) return null;
        baby.SetPersistenceRequired();
        return baby;
    }

    public void SetDespawnDelay(int despawnDelay) => _despawnDelay = despawnDelay;

    public int GetDespawnDelay() => _despawnDelay;

    public bool IsLeashedToWanderingTrader() => GetLeashHolder() is WanderingTrader;

    public bool IsLeashedToSomethingOtherThanWanderingTrader()
        => GetLeashHolder() is not null and not WanderingTrader;

    public override SoundEvent GetAmbientSound() => SoundEvents.LlamaAmbient;
    public override SoundEvent? GetHurtSound(DamageSource source) => SoundEvents.LlamaHurt;
    public override SoundEvent? GetDeathSound() => SoundEvents.LlamaDeath;
    public override float GetSoundVolume() => 0.8f;

    public override InteractionResult MobInteract(Player player, InteractionHand hand)
    {
        var stack = player.GetItemInHand(hand);
        if (!stack.IsEmpty() && IsFood(stack) && !IsBaby)
        {
            if (Level is ServerLevel)
            {
                if (GetAge() == 0 && CanFallInLove())
                {
                    SetInLove(player);
                    stack.Shrink(1);
                    return InteractionResult.SuccessServer;
                }
                if (IsBaby)
                {
                    AgeUp((int)(stack.GetCount() / 20.0), true);
                    stack.Shrink(1);
                    return InteractionResult.SuccessServer;
                }
            }
            return InteractionResult.Success;
        }
        return base.MobInteract(player, hand);
    }

    public override SpawnGroupData? FinalizeSpawn(ServerLevel level, EntitySpawnReason spawnReason,
        SpawnGroupData? groupData)
    {
        if (spawnReason == EntitySpawnReason.EVENT) SetAge(0);
        groupData ??= new AgeableMobGroupData(false);
        return base.FinalizeSpawn(level, spawnReason, groupData);
    }

    public override void Tick()
    {
        base.Tick();
        if (Level is ServerLevel && !NoAi)
        {
            Leashable.TickLeash((ServerLevel)Level, this);
            MaybeDespawn();
        }
    }

    protected override void CustomServerAiStep()
    {
        base.CustomServerAiStep();
        if (Level is not ServerLevel) return;
        if (GetLeashHolder() is { } holder && Pos.DistanceToSqr(holder.Pos) > 9.0)
            GetNavigation().MoveTo(holder, 1.0);
    }

    private void MaybeDespawn()
    {
        if (!CanDespawn()) return;
        if (GetLeashHolder() is WanderingTrader trader)
            _despawnDelay = trader.GetDespawnDelay() - 1;
        else
            _despawnDelay--;
        if (_despawnDelay > 0) return;
        ((Leashable)this).DropLeash();
        Discard();
    }

    private bool CanDespawn()
        => !PersistenceRequired && !IsLeashedToSomethingOtherThanWanderingTrader() && !IsVehicle && !IsPassenger;

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        tag.PutInt("DespawnDelay", _despawnDelay);
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        _despawnDelay = tag.GetIntOr("DespawnDelay", DefaultDespawnDelay);
    }

    //TraderLlamaDefendWanderingTraderGoal targets the mob that last hurt the leashed trader
    protected sealed class TraderLlamaDefendWanderingTraderGoal : TargetGoal
    {
        private readonly TraderLlama _llama;
        private int _timestamp;

        public TraderLlamaDefendWanderingTraderGoal(TraderLlama llama) : base(llama, false)
        {
            _llama = llama;
            SetFlags(Flag.Target);
        }

        public override bool CanUse()
        {
            var holder = _llama.GetLeashHolder();
            if (holder is not WanderingTrader owner) return false;
            var attacker = owner.GetLastHurtByMob();
            var timestamp = owner.GetLastHurtByMobTimestamp();
            if (timestamp == _timestamp || attacker is null || !_llama.CanAttack(attacker)) return false;
            TargetMob = attacker;
            return true;
        }

        protected override LivingEntity? FindTarget()
        {
            var holder = _llama.GetLeashHolder();
            if (holder is not WanderingTrader owner) return null;
            var attacker = owner.GetLastHurtByMob();
            return attacker is not null && owner.GetLastHurtByMobTimestamp() != _timestamp && _llama.CanAttack(attacker)
                ? attacker
                : null;
        }

        public override void Start()
        {
            Mob.SetTarget(TargetMob);
            if (_llama.GetLeashHolder() is WanderingTrader owner)
                _timestamp = owner.GetLastHurtByMobTimestamp();
            base.Start();
        }
    }
}
