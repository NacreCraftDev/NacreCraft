using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Entity.Ai;
using AnimalBase = NacreCraft.Game.World.Entity.Animal.Animal;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using AttributeModifier = NacreCraft.Registry.EntityAttribute.AttributeModifier;
using AttributeOperation = NacreCraft.Registry.EntityAttribute.AttributeOperation;
using EntityAttributes = NacreCraft.Registry.EntityAttribute.Attributes;

namespace NacreCraft.Game.World.Entity.Monster;

//Strider an animal that walks on lava and can be saddled, maps to vanilla net.minecraft.world.entity.monster.Strider
//Freezing damage, warped fungus steering input and riding movement are not wired yet
public class Strider : AnimalBase, ItemSteerable
{
    private static readonly EntityDataAccessor<int> DataBoostTime = new(18, EntityDataSerializers.IntId);
    private static readonly EntityDataAccessor<bool> DataSuffocating = new(19, EntityDataSerializers.BooleanId);
    private static readonly Identifier SuffocatingModifierId = Identifier.WithDefaultNamespace("suffocating");

    private readonly ItemBasedSteering _steering;
    private TemptGoal? _temptGoal;

    public Strider(EntityType<object> type) : base(type)
    {
        SyncedData.Define(DataBoostTime, 0);
        SyncedData.Define(DataSuffocating, false);
        _steering = new ItemBasedSteering(SyncedData, DataBoostTime);
    }

    public override bool IsSensitiveToWater => true;

    public bool IsSuffocating() => SyncedData.Get(DataSuffocating);

    public void SetSuffocating(bool flag)
    {
        if (IsSuffocating() == flag) return;
        SyncedData.Set(DataSuffocating, flag);
        var speed = Attributes?.GetInstance(EntityAttributes.MovementSpeed);
        if (speed is null) return;
        if (flag)
        {
            if (speed.HasModifier(SuffocatingModifierId)) speed.RemoveModifier(SuffocatingModifierId);
            speed.AddTransientModifier(new AttributeModifier(SuffocatingModifierId, -0.34,
                AttributeOperation.AddMultipliedBase));
        }
        else
        {
            speed.RemoveModifier(SuffocatingModifierId);
        }
    }

    private bool IsBeingTempted() => _temptGoal?.IsRunning() == true;

    protected override void RegisterGoals()
    {
        GoalSelector.AddGoal(0, new FloatGoal(this));
        _temptGoal = new TemptGoal(this, 1.2, stack => IsFood(stack), false);
        GoalSelector.AddGoal(4, _temptGoal);
        GoalSelector.AddGoal(5, new FollowParentGoal(this, 1.1));
        GoalSelector.AddGoal(6, new WaterAvoidingRandomStrollGoal(this, 1.0));
        GoalSelector.AddGoal(7, new LookAtPlayerGoal(this, typeof(Player), 6.0f));
        GoalSelector.AddGoal(8, new RandomLookAroundGoal(this));
    }

    public override bool IsInLava
        => Level is ServerLevel level && level.GetFluidState(BlockPosition()).IsLava;

    public override bool IsFood(ItemStack stack) => stack.Is(ItemTags.StriderFood);

    public override AgeableMob? GetBreedOffspring(ServerLevel level, AgeableMob partner)
        => EntityTypes.STRIDER.Create(level) as AgeableMob;

    public override InteractionResult MobInteract(Player player, InteractionHand hand)
    {
        var hasFood = IsFood(player.GetItemInHand(hand));
        if (!hasFood && IsSaddled() && !IsVehicle && !player.IsSecondaryUseActive())
        {
            if (Level is ServerLevel) player.StartRiding(this);
            return InteractionResult.Success;
        }
        var result = base.MobInteract(player, hand);
        return result.ConsumesAction ? result : InteractionResult.Pass;
    }

    //GetControllingPassenger a saddled strider is steered by a player holding a warped fungus on a stick, maps to vanilla Strider.getControllingPassenger
    public override LivingEntity? GetControllingPassenger()
    {
        if (IsSaddled() && GetFirstPassenger() is Player player)
        {
            var fungus = BuiltInRegistries.ITEM.GetValue(
                Identifier.WithDefaultNamespace("warped_fungus_on_a_stick"));
            if (fungus is not null && player.IsHolding(fungus)) return player;
        }
        return base.GetControllingPassenger();
    }

    public override void OnSyncedDataUpdated<T>(EntityDataAccessor<T> accessor)
    {
        if (accessor.Index == DataBoostTime.Index && accessor.SerializerId == DataBoostTime.SerializerId
            && Level is not ServerLevel)
            _steering.OnSynced();
        base.OnSyncedDataUpdated(accessor);
    }

    public bool Boost() => _steering.Boost(GetRandom());

    public override void Tick()
    {
        if (IsBeingTempted() && GetRandom().NextInt(140) == 0)
            PlaySound(SoundEvents.StriderHappy, 1.0f, 1.0f);
        else if (IsPanicking() && GetRandom().NextInt(60) == 0)
            PlaySound(SoundEvents.StriderRetreat, 1.0f, 1.0f);
        if (Level is ServerLevel level && !NoAi)
        {
            var stateInside = level.GetBlockState(BlockPosition());
            var stateOn = level.GetBlockState(GetOnPos());
            var inWarmBlocks = (stateInside is { } inside && inside.Is(BlockTags.StriderWarmBlocks))
                               || (stateOn is { } on && on.Is(BlockTags.StriderWarmBlocks))
                               || level.GetFluidState(BlockPosition()).IsLava
                               || level.GetFluidState(BlockPosition().Offset(0, 1, 0)).IsLava;
            var onWarmStrider = Vehicle is Strider strider && !strider.IsSuffocating();
            SetSuffocating(!inWarmBlocks && !onWarmStrider);
        }
        if (IsInLava && !IsVehicle)
        {
            var velocity = Velocity;
            SetDeltaMovement(new Vec3(velocity.X, velocity.Y < 0.0 ? 0.0 : velocity.Y, velocity.Z));
        }
        base.Tick();
    }

    public override SoundEvent? GetAmbientSound()
        => IsBeingTempted() || IsPanicking() ? null : SoundEvents.StriderAmbient;

    public override SoundEvent? GetHurtSound(DamageSource source) => SoundEvents.StriderHurt;

    public override SoundEvent? GetDeathSound() => SoundEvents.StriderDeath;

    public override SoundEvent? GetStepSound() => IsInLava ? SoundEvents.StriderStepLava : SoundEvents.StriderStep;

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
    }
}
