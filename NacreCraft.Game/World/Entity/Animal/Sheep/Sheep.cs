using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Loot;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Util;

namespace NacreCraft.Game.World.Entity.Animal.Sheep;

//Sheep a shearable wool animal with a dye color, maps to vanilla net.minecraft.world.entity.animal.sheep.Sheep
//Spawn color selection, loot-table shearing and wool regrowth sounds are degraded; they are listed in the batch notes
public class Sheep : Animal, Shearable
{
    private const byte ShearedFlag = 16;
    private const int EatAnimationTicks = 40;

    private static readonly EntityDataAccessor<byte> DataWoolId = new(18, EntityDataSerializers.Byte);
    private static readonly EntityDimensions BabyDimensions = EntityDimensions.Scalable(0.45f, 0.65f).WithEyeHeight(0.65625f);

    private int _eatAnimationTick;
    private EatBlockGoal? _eatBlockGoal;

    public Sheep(EntityType<object> type) : base(type)
    {
        SyncedData.Define(DataWoolId, (byte)0);
    }

    protected override void RegisterGoals()
    {
        _eatBlockGoal = new EatBlockGoal(this);
        GoalSelector.AddGoal(0, new FloatGoal(this));
        GoalSelector.AddGoal(1, new PanicGoal(this, 1.25));
        GoalSelector.AddGoal(2, new BreedGoal(this, 1.0));
        GoalSelector.AddGoal(3, new TemptGoal(this, 1.1, stack => stack.Is(ItemTags.SheepFood), false));
        GoalSelector.AddGoal(4, new FollowParentGoal(this, 1.1));
        GoalSelector.AddGoal(5, _eatBlockGoal);
        GoalSelector.AddGoal(6, new WaterAvoidingRandomStrollGoal(this, 1.0));
        GoalSelector.AddGoal(7, new LookAtPlayerGoal(this, typeof(Player), 6.0f));
        GoalSelector.AddGoal(8, new RandomLookAroundGoal(this));
    }

    public override bool IsFood(ItemStack stack) => stack.Is(ItemTags.SheepFood);

    protected override void CustomServerAiStep()
    {
        _eatAnimationTick = _eatBlockGoal?.GetEatAnimationTick() ?? 0;
        base.CustomServerAiStep();
    }

    public DyeColor GetColor() => DyeColor.ById(SyncedData.Get(DataWoolId) & 15);

    public void SetColor(DyeColor color)
    {
        var current = SyncedData.Get(DataWoolId);
        SyncedData.Set(DataWoolId, (byte)((current & 240) | (color.Id & 15)));
    }

    public bool IsSheared() => (SyncedData.Get(DataWoolId) & ShearedFlag) != 0;

    public void SetSheared(bool sheared)
    {
        var current = SyncedData.Get(DataWoolId);
        SyncedData.Set(DataWoolId, sheared ? (byte)(current | ShearedFlag) : (byte)(current & ~ShearedFlag));
    }

    public override InteractionResult MobInteract(Player player, InteractionHand hand)
    {
        var stack = player.GetItemInHand(hand);
        if (IsItem(stack, "shears"))
        {
            if (Level is ServerLevel serverLevel && ReadyForShearing())
            {
                Shear(serverLevel, SoundSource.Players, stack);
                return InteractionResult.SuccessServer;
            }
            return InteractionResult.Consume;
        }
        return base.MobInteract(player, hand);
    }

    public override void Tick()
    {
        if (Level is not ServerLevel) _eatAnimationTick = Math.Max(0, _eatAnimationTick - 1);
        base.Tick();
    }

    public float GetHeadEatPositionScale(float partialTick)
    {
        if (_eatAnimationTick <= 0) return 0f;
        if (_eatAnimationTick >= 4 && _eatAnimationTick <= 36) return 1f;
        if (_eatAnimationTick < 4) return (_eatAnimationTick - partialTick) / 4f;
        return -((_eatAnimationTick - EatAnimationTicks) - partialTick) / 4f;
    }

    public float GetHeadEatAngleScale(float partialTick)
    {
        if (_eatAnimationTick > 4 && _eatAnimationTick <= 36)
        {
            var scale = ((_eatAnimationTick - 4) - partialTick) / 32f;
            return 0.62831855f + 0.21991149f * Mth.Sin(scale * 28.7f);
        }
        if (_eatAnimationTick > 0) return 0.62831855f;
        return XRot * (MathF.PI / 180f);
    }

    public bool ReadyForShearing() => !IsSheared() && !IsBaby;

    public void Shear(ServerLevel level, SoundSource source, ItemStack tool)
    {
        if (!ReadyForShearing()) return;
        SetSheared(true);
        PlaySound(SoundEvents.SheepShear, 1f, 1f);
        if (DropFromGiftLootTable(level, BuiltInLootTables.SheepShear,
                stack => SpawnAtLocation(level, stack, 1.0f)))
            return;
        var count = 1 + GetRandom().NextInt(3);
        var woolId = GetColor().Name + "_wool";
        for (var i = 0; i < count; i++) SpawnAtLocation(level, StackOf(woolId), 1.0f);
    }

    public override AgeableMob? GetBreedOffspring(ServerLevel level, AgeableMob partner)
    {
        var sheep = (Sheep?)EntityTypes.SHEEP.Create(level);
        if (sheep is not null && partner is Sheep other)
            sheep.SetColor(GetRandom().NextBoolean() ? GetColor() : other.GetColor());
        return sheep;
    }

    public override void Ate()
    {
        base.Ate();
        SetSheared(false);
        AgeUp(60);
    }

    public EntityDimensions GetDefaultDimensions(Pose pose)
        => IsBaby ? BabyDimensions : EntityDimensions.Scalable((float)Width, (float)Height);

    public override SoundEvent? GetAmbientSound() => SoundEvents.SheepAmbient;
    public override SoundEvent? GetHurtSound(NacreCraft.Game.World.Damage.DamageSource source) => SoundEvents.SheepHurt;
    public override SoundEvent? GetDeathSound() => SoundEvents.SheepDeath;
    public override SoundEvent? GetStepSound() => SoundEvents.SheepStep;

    public static DyeColor GetRandomSheepColor(ServerLevel level, BlockPos pos)
        => SheepColorSpawnRules.GetSheepColor(level.GetBiome(pos), level.Random);

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        tag.PutBoolean("Sheared", IsSheared());
        tag.PutInt("Color", GetColor().Id);
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        SetSheared(tag.GetBooleanOr("Sheared", false));
        SetColor(DyeColor.ById(tag.GetIntOr("Color", DyeColor.White.Id)));
    }

    private static bool IsItem(ItemStack stack, string id)
        => !stack.IsEmpty() && stack.GetItem().Id == Identifier.WithDefaultNamespace(id);

    private static ItemStack StackOf(string id)
    {
        var item = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace(id))
                   ?? throw new InvalidOperationException("Missing item " + id);
        return new ItemStack(item.BuiltInRegistryHolder, 1, NacreCraft.Game.World.Items.Component.DataComponentPatch.Empty);
    }
}
