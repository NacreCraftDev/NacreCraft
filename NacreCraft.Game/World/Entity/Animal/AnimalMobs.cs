using NacreCraft.Game.Server;
using NacreCraft.Game.World.Items;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Animal;

//Animal base of breedable animals, maps to vanilla net.minecraft.world.entity.animal.Animal
//Breeding love state and child spawning are ported; AI goals and eating sounds are not
public abstract class Animal : AgeableMob
{
    public const int ParentAgeAfterBreeding = 6000;

    private int _inLove;
    private ServerPlayer? _loveCause;

    protected Animal(EntityType<object> type) : base(type)
    {
    }

    public abstract bool IsFood(ItemStack stack);

    public bool IsInLove => _inLove > 0;
    public int GetInLoveTime() => _inLove;
    public ServerPlayer? GetLoveCause() => _loveCause;

    public virtual bool CanFallInLove() => !IsBaby && _inLove == 0;

    public virtual void SetInLove(Player? player)
    {
        _inLove = 600;
        _loveCause = player as ServerPlayer;
    }

    public void SetInLoveTime(int time) => _inLove = time;

    public void ResetLove()
    {
        _inLove = 0;
        _loveCause = null;
    }

    public virtual bool CanMate(Animal partner) => !IsBaby && IsInLove && partner.IsInLove;

    //SpawnChildFromBreeding creates the child and ages both parents, maps to vanilla spawnChildFromBreeding
    public virtual void SpawnChildFromBreeding(ServerLevel level, Animal partner)
    {
        if (GetBreedOffspring(level, partner) is not { } child) return;
        child.SetAge(0);
        child.Pos = Pos;
        level.AddEntity(child);
        AgeUp(ParentAgeAfterBreeding, true);
        partner.AgeUp(ParentAgeAfterBreeding, true);
        ResetLove();
        partner.ResetLove();
    }

    public virtual InteractionResult MobInteract(Player player, NacreCraft.Game.Network.Protocol.Game.InteractionHand hand)
    {
        var stack = player.GetItemInHand(hand);
        if (!IsFood(stack) || !CanFallInLove()) return InteractionResult.Pass;
        if (Level is ServerLevel)
        {
            SetInLove(player);
            stack.Shrink(1);
        }
        return InteractionResult.SuccessServer;
    }

    protected override void AddAdditionalSaveData(NacreCraft.Nbt.CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        tag.PutInt("InLove", _inLove);
    }

    protected override void ReadAdditionalSaveData(NacreCraft.Nbt.CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        _inLove = tag.GetIntValue("InLove");
    }

    public override void Tick()
    {
        base.Tick();
        if (_inLove > 0) _inLove--;
    }
}

//AgeableWaterCreature a water creature with an age, maps to vanilla net.minecraft.world.entity.animal.AgeableWaterCreature
//Drowning/air-supply handling waits for the living-entity air layer
public abstract class AgeableWaterCreature : AgeableMob
{
    protected AgeableWaterCreature(EntityType<object> type) : base(type)
    {
    }

    public virtual bool CheckSpawnObstruction(ServerLevel level)
        => level.GetBlockState(BlockPosition()) is { IsAir: true };

    public static bool CheckSurfaceAgeableWaterCreatureSpawnRules(EntityType<object> type, ServerLevel level,
        EntitySpawnReason reason, BlockPos pos, NacreCraft.Util.Random.RandomSource random)
        => level.GetBlockState(pos) is { IsAir: true };
}

//TemperatureVariants the temperate/warm/cold variant ids, maps to vanilla TemperatureVariants
public static class TemperatureVariants
{
    public static readonly Identifier Temperate = Identifier.WithDefaultNamespace("temperate");
    public static readonly Identifier Warm = Identifier.WithDefaultNamespace("warm");
    public static readonly Identifier Cold = Identifier.WithDefaultNamespace("cold");
}
