using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Entity.Ai.Navigation;
using NacreCraft.Game.World.Entity.Animal.Frog;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Particle;
using NacreCraft.Nbt;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Animal.Fish;

//Tadpole a fish that grows into a frog when it reaches adulthood, maps to vanilla net.minecraft.world.entity.animal.frog.Tadpole
public sealed class Tadpole : AbstractFish
{
    public const float HitboxWidth = 0.4f;
    public const float HitboxHeight = 0.3f;
    public static int TicksToBeFrog = 24000;

    private static readonly EntityDataAccessor<bool> DataAgeLocked =
        new(17, EntityDataSerializers.BooleanId);

    private int _age;

    public Tadpole(EntityType<object> type) : base(type)
    {
        SyncedData.Define(DataAgeLocked, false);
        MoveControl = new FishMoveControl(this);
    }

    protected override PathNavigation CreateNavigation(ServerLevel level)
        => new WaterBoundPathNavigation(this, level);

    protected override SoundEvent GetFlopSound() => SoundEvents.TadpoleFlop;

    public override SoundEvent? GetAmbientSound() => null;

    public override SoundEvent? GetHurtSound(NacreCraft.Game.World.Damage.DamageSource source) => SoundEvents.TadpoleHurt;

    public override SoundEvent? GetDeathSound() => SoundEvents.TadpoleDeath;

    public override SoundEvent GetPickupSound() => SoundEvents.BucketFillTadpole;

    public override ItemStack GetBucketItemStack() => BucketStack("tadpole_bucket");

    //Tadpoles returned from a bucket always count as from-bucket; the flag is not stored on the entity
    public override bool FromBucket() => true;

    public override void SetFromBucket(bool fromBucket) { }

    public int GetAge() => _age;

    public void SetAge(int newAge)
    {
        _age = newAge;
        if (_age >= TicksToBeFrog) GrowUp();
    }

    public bool IsAgeLocked() => SyncedData.Get(DataAgeLocked);

    public void SetAgeLocked(bool locked) => SyncedData.Set(DataAgeLocked, locked);

    public int GetTicksLeftUntilAdult() => Math.Max(0, TicksToBeFrog - _age);

    public override void Tick()
    {
        base.Tick();
        if (Level is ServerLevel && !IsAgeLocked()) SetAge(_age + 1);
        if (Level is ServerLevel level && IsAgeLocked() && TickCount % 4 == 0)
            level.SendParticles(ParticleTypes.HappyVillager, Pos.Add(0, 0.5, 0), 1);
    }

    public override InteractionResult MobInteract(Player player, InteractionHand hand)
    {
        var stack = player.GetItemInHand(hand);
        if (stack.Is(ItemTags.FrogFood) && !IsAgeLocked())
        {
            if (Level is ServerLevel level)
            {
                stack.Shrink(1);
                var speedUp = AgeableMob.GetSpeedUpSecondsWhenFeeding(GetTicksLeftUntilAdult());
                SetAge(_age + speedUp * 20);
                level.SendParticles(ParticleTypes.HappyVillager, Pos.Add(0, 0.5, 0), 1);
            }
            return InteractionResult.SuccessServer;
        }
        if (!stack.IsEmpty() && stack.GetItem().Id == Identifier.WithDefaultNamespace("golden_dandelion"))
        {
            if (Level is ServerLevel)
            {
                ToggleAgeLocked(player, stack);
            }
            return InteractionResult.SuccessServer;
        }
        return Bucketable.TryBucketMobPickup(player, hand, this) ?? base.MobInteract(player, hand);
    }

    private void ToggleAgeLocked(Player player, ItemStack stack)
    {
        SetAgeLocked(!IsAgeLocked());
        SetAge(0);
        stack.Shrink(1);
        if (IsAgeLocked()) SetPersistenceRequired();
        PlaySound(IsAgeLocked() ? SoundEvents.GoldenDandelionUse : SoundEvents.GoldenDandelionUnuse, 1f, 1f);
    }

    private void GrowUp()
    {
        if (Level is not ServerLevel level) return;
        if (EntityTypes.FROG.Create(level) is not NacreCraft.Game.World.Entity.Animal.Frog.Frog frog) return;
        ConversionType.SINGLE.Convert(this, frog, ConversionParams.Single(this, false, false));
        frog.FinalizeSpawn(level, EntitySpawnReason.CONVERSION, null);
        frog.SetPersistenceRequired();
        level.AddEntity(frog);
        PlaySound(SoundEvents.TadpoleGrowUp, 0.15f, 1f);
        Discard();
    }

    public override void SaveToBucketTag(ItemStack bucket)
    {
        Bucketable.SaveDefaultDataToBucketTag(this, bucket);
        var existing = bucket.Get(DataComponents.BUCKET_ENTITY_DATA) as CustomData ?? CustomData.Empty;
        var updated = existing.Update(tag =>
        {
            tag.PutInt("Age", _age);
            tag.PutBoolean("AgeLocked", IsAgeLocked());
        });
        if (!updated.IsEmpty) bucket.Set(DataComponents.BUCKET_ENTITY_DATA, updated);
    }

    public override void LoadFromBucketTag(CompoundTag tag)
    {
        Bucketable.LoadDefaultDataFromBucketTag(this, tag);
        if (tag.GetInt("Age") is { } age) SetAge(age.Value);
        SetAgeLocked(tag.GetBooleanOr("AgeLocked", false));
    }

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        tag.PutInt("Age", _age);
        tag.PutBoolean("AgeLocked", IsAgeLocked());
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        SetAge(tag.GetIntOr("Age", 0));
        SetAgeLocked(tag.GetBooleanOr("AgeLocked", false));
    }
}
