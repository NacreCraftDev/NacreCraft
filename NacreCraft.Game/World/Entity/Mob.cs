using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Entity.Ai.Navigation;
using NacreCraft.Game.World.Entity.Ai.Sensing;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Loot;
using NacreCraft.Game.World.Pathfinder;
using NacreCraft.Nbt;
using NacreCraft.Registry;
using NacreCraft.Registry.EntityAttribute;
using AttributeOperation = NacreCraft.Registry.EntityAttribute.AttributeOperation;
using AttributeModifier = NacreCraft.Registry.EntityAttribute.AttributeModifier;
using NacreCraft.Storage;
using NacreCraft.Util;
using NacreCraft.Util.Random;
//The attribute constants class shares a name with the Attributes instance property on Entity, so referencing the constants needs an alias
using EntityAttributes = NacreCraft.Registry.EntityAttribute.Attributes;

namespace NacreCraft.Game.World.Entity;

//Mob mob entity, maps to vanilla net.minecraft.world.entity.Mob
//Extends Entity and holds an entity type reference and AI flags
//Concrete mob classes (zombie/pig etc.) are added as needed once AI/pathfinding lands; for now the type factory builds Mob directly
public class Mob : LivingEntity, Targeting, Leashable, EquipmentUser
{
    private readonly EntityType<object> _type;
    private DropChances _dropChances = DropChances.Default;

    //PathfindingMalus per-mob path type costs, maps to vanilla pathfindingMalus
    //A type without an explicit cost falls back to the cost baked into the type itself
    private readonly Dictionary<PathType, float> _pathfindingMalus = new();
    //_guaranteedDrops slots whose equipment must drop on death, maps to vanilla guaranteedDrop
    //The drop table is not wired up yet, so the set only records the intent
    private readonly HashSet<EquipmentSlot> _guaranteedDrops = new();
    private RandomSource? _random;

    //_sensing line-of-sight cache sampled by targeting conditions and cleaned every AI step
    private readonly Sensing _sensing;

    //GoalSelector the mob's behavior goals, maps to vanilla goalSelector
    public GoalSelector GoalSelector { get; } = new();

    //TargetSelector the mob's target selection goals, maps to vanilla targetSelector
    public GoalSelector TargetSelector { get; } = new();

    //MoveControl/LookControl/JumpControl the mob's movement, look and jump controls
    public MoveControl MoveControl { get; protected set; }
    public LookControl LookControl { get; }
    public JumpControl JumpControl { get; }

    //Navigation the path navigation, created lazily once the level is known
    private PathNavigation? _navigation;

    public PathNavigation? NavigationOrNull => _navigation;

    //Mob constructor, the entity type is passed at registry registration and determines the registry name and network index
    //The attribute map is looked up by type from DefaultAttributes, all species differences live there, an unregistered type falls back to an empty map
    public Mob(EntityType<object> type)
    {
        _type = type;
        _sensing = new Sensing(this);
        SetAttributes(new AttributeMap(DefaultAttributes.GetSupplier(type) ?? AttributeSupplier.Empty));
        MoveControl = new MoveControl(this);
        LookControl = new LookControl(this);
        JumpControl = new JumpControl(this);
        RegisterGoals();
    }

    //RegisterGoals lets each species add its goals, maps to vanilla registerGoals
    protected virtual void RegisterGoals()
    {
    }

    public GoalSelector GetGoalSelector() => GoalSelector;

    public MoveControl GetMoveControl() => MoveControl;

    public LookControl GetLookControl() => LookControl;

    public JumpControl GetJumpControl() => JumpControl;

    //GetNavigation returns the path navigation, creating it once the level is available, maps to vanilla getNavigation
    public virtual PathNavigation GetNavigation()
    {
        if (_navigation is not null) return _navigation;
        if (Level is not ServerLevel level)
            throw new InvalidOperationException("Mob has no server level yet, navigation cannot be created");
        return _navigation = CreateNavigation(level);
    }

    //CreateNavigation builds the navigation implementation, ground walking by default
    protected virtual PathNavigation CreateNavigation(ServerLevel level) => new GroundPathNavigation(this, level);

    public virtual int GetHeadRotSpeed() => 10;

    public virtual int GetMaxHeadXRot() => 40;

    public virtual int GetMaxHeadYRot() => 75;

    //GetControllingPassenger the first passenger that may steer this mob, maps to vanilla Mob.getControllingPassenger
    public virtual LivingEntity? GetControllingPassenger()
    {
        var first = GetFirstPassenger();
        return !NoAi && first is Mob passenger && passenger.CanControlVehicle() ? passenger : null;
    }

    //HasControllingPassenger whether a passenger currently steers this mob, maps to vanilla hasControllingPassenger
    public virtual bool HasControllingPassenger() => GetControllingPassenger() is not null;

    //NoActionTime ticks the mob spent without moving, maps to vanilla noActionTime
    public int NoActionTime { get; private set; }

    public int GetNoActionTime() => NoActionTime;

    private int _ambientSoundTime = 80;

    //GetAmbientSound the idle sound, maps to vanilla getAmbientSound
    public virtual SoundEvent? GetAmbientSound() => null;

    //Is whether the entity type belongs to an entity type tag, maps to vanilla Entity.is(TagKey<EntityType<?>>)
    public bool Is(TagKey<EntityType<object>> tag)
        => Type is { } type
           && BuiltInRegistries.ENTITY_TYPE.Get(tag)?.Contains(BuiltInRegistries.ENTITY_TYPE.WrapAsHolder(type)) == true;

    //PlayAmbientSound plays the idle sound when one exists, maps to vanilla Mob.playAmbientSound
    public virtual void PlayAmbientSound()
    {
        if (Silent) return;
        if (GetAmbientSound() is { } ambient) MakeSound(ambient, GetSoundVolume(), GetVoicePitch());
    }

    //Ate called when the mob finishes eating a block, maps to vanilla ate
    public virtual void Ate()
    {
    }

    //MobInteract handles a player interaction, maps to vanilla Mob.mobInteract
    public virtual InteractionResult MobInteract(Player player, InteractionHand hand) => InteractionResult.Pass;

    //PlayerTouch called when a player collides with this mob, maps to vanilla Entity.playerTouch
    public virtual void PlayerTouch(Player player) { }

    //--- target and melee attack, maps to vanilla Mob target/attack API ---

    private LivingEntity? _target;
    private bool _aggressive;
    private int _lastHurtByMobTimestamp;

    public virtual LivingEntity? GetTarget() => _target;

    public LivingEntity? GetTargetUnchecked() => _target;

    public virtual void SetTarget(LivingEntity? target)
        => _target = target is not null && !target.IsRemoved ? target : null;

    public int GetLastHurtByMobTimestamp() => _lastHurtByMobTimestamp;

    public void SetLastHurtByMobTimestamp(int timestamp) => _lastHurtByMobTimestamp = timestamp;

    //CanBeLeashed whether a leash may be attached, maps to vanilla Mob.canBeLeashed
    //Enemy monsters cannot be leashed; species overrides such as ambient creatures may narrow this further
    public virtual bool CanBeLeashed() => this is not NacreCraft.Game.World.Entity.Monster.Enemy;

    //CanAttack whether this mob may attack the target, maps to vanilla canAttack
    public override bool CanAttack(LivingEntity? target)
        => target is not null && !ReferenceEquals(target, this) && !target.IsRemoved && !target.IsDeadOrDying;

    //GetSensing the mob's per-tick line-of-sight cache, maps to vanilla getSensing
    public Sensing GetSensing() => _sensing;

    //IsSaddled whether the saddle slot holds an item equippable in that slot, maps to vanilla isSaddled
    public virtual bool IsSaddled() => HasValidEquippableItemForSlot(EquipmentSlot.SADDLE);

    //HasValidEquippableItemForSlot checks a non-empty slot whose stack is equippable into that slot, maps to vanilla helper
    protected bool HasValidEquippableItemForSlot(EquipmentSlot slot)
        => HasItemInSlot(slot) && IsEquippableInSlot(GetItemBySlot(slot), slot);

    //WantsToPickUp whether the mob wants this item stack, maps to vanilla wantsToPickUp
    public virtual bool WantsToPickUp(ServerLevel level, ItemStack stack) => false;

    //IsWithinMeleeAttackRange whether the target is inside the melee reach, maps to vanilla isWithinMeleeAttackRange
    public virtual bool IsWithinMeleeAttackRange(LivingEntity target)
    {
        var reach = Width + target.Width + 0.5;
        return Pos.DistanceToSqr(target.Pos) <= reach * reach;
    }

    //DoHurtTarget applies the mob attack damage, maps to vanilla doHurtTarget
    public virtual bool DoHurtTarget(ServerLevel level, LivingEntity target)
    {
        var source = DamageSources().MobAttack(this);
        if (!target.HurtServer(level, source, (float)GetAttributeValue(EntityAttributes.AttackDamage))) return false;
        if (target.IsDeadOrDying) KilledEntity(level, target, source);
        return true;
    }

    //KilledEntity called after this mob's hit killed the target, maps to vanilla killedEntity
    public virtual bool KilledEntity(ServerLevel level, LivingEntity entity, NacreCraft.Game.World.Damage.DamageSource source)
        => true;

    public bool IsAggressive() => _aggressive;

    public void SetAggressive(bool aggressive) => _aggressive = aggressive;

    //Tick runs the level tick then the server AI step, maps to the vanilla split between Entity.tick and LivingEntity.aiStep
    public override void Tick()
    {
        base.Tick();
        if (Level is ServerLevel serverLevel)
        {
            if (GetLeashHolder() is not null) Leashable.TickLeash(serverLevel, this);
            if (!NoAi) ServerAiStep();
        }
    }

    //ServerAiStep runs selectors every other tick and ticks all running goals, maps to vanilla serverAiStep
    protected virtual void ServerAiStep()
    {
        if (GetSpeed() > 0f) NoActionTime = 0;
        else NoActionTime++;
        _sensing.Tick();
        //Brain-driven mobs run their memory/sensor/behavior runtime before the goal selectors.
        //The two systems are independent: a species opts into a brain by calling SetBrain, and either one may drive movement.
        if (Level is ServerLevel brainLevel && HasBrain()) GetBrain().Tick(brainLevel, this);
        if ((TickCount + EntityId) % 2 == 0)
        {
            TargetSelector.Tick();
            GoalSelector.Tick();
        }
        else
        {
            TargetSelector.TickRunningGoals(false);
            GoalSelector.TickRunningGoals(false);
        }
        GetNavigation().Tick();
        CustomServerAiStep();
        if (--_ambientSoundTime <= 0 && GetAmbientSound() is not null)
        {
            _ambientSoundTime = 100 + GetRandom().NextInt(100);
            PlayAmbientSound();
        }
        MoveControl.Tick();
        LookControl.Tick();
        JumpControl.Tick();
    }

    //CustomServerAiStep species-specific AI work run after the selectors, maps to vanilla customServerAiStep
    protected virtual void CustomServerAiStep()
    {
    }

    //A living entity's gravity/knockback resistance/safe fall distance/fall damage multiplier/step height all go through attributes
    //Maps to the points where vanilla LivingEntity overrides Entity and reads attributes
    public override double DefaultGravity => GetAttributeValue(EntityAttributes.Gravity);
    public override double KnockbackResistance => GetAttributeValue(EntityAttributes.KnockbackResistance);
    public override double SafeFallDistance => GetAttributeValue(EntityAttributes.SafeFallDistance);
    public override double FallDamageMultiplier => GetAttributeValue(EntityAttributes.FallDamageMultiplier);
    public override double MaxUpStep => GetAttributeValue(EntityAttributes.StepHeight);

    //Id entity registry name taken from the bound type
    public override Identifier Id => _type.Id;

    //Type entity type, the tracker uses it to get the tracking range and network index
    public override EntityType<object>? Type => _type;

    //A mob is a living entity and blocks block placement, maps to blocksBuilding being enabled in the vanilla LivingEntity constructor
    public override bool BlocksBuilding => true;

    //A mob is a living entity and takes fall damage, maps to vanilla LivingEntity overriding Entity
    public override bool TakesFallDamage => true;

    //NoAi whether AI is disabled, default false, aligned with the vanilla NoAI NBT tag
    public bool NoAi { get; set; }

    //TargetUuid UUID of the current attack target, a placeholder until the AI subsystem is ready
    public Guid? TargetUuid { get; set; }

    //PersistenceRequired whether to force persistence without unloading, default false
    public bool PersistenceRequired { get; set; }

    //GetPathfindingMalus extra cost this mob assigns to a path type, maps to vanilla getPathfindingMalus
    public virtual float GetPathfindingMalus(PathType pathType)
        => _pathfindingMalus.TryGetValue(pathType, out var malus) ? malus : pathType.GetMalus();

    public void SetPathfindingMalus(PathType pathType, float malus) => _pathfindingMalus[pathType] = malus;

    //OnPathfindingStart hooks a mob can use to adjust itself around a pathfinding run, maps to vanilla onPathfindingStart
    public virtual void OnPathfindingStart() { }

    //OnPathfindingDone hook paired with OnPathfindingStart, maps to vanilla onPathfindingDone
    public virtual void OnPathfindingDone() { }

    //GetMaxFallDistance how far this mob is willing to drop while pathfinding, maps to vanilla getMaxFallDistance
    //Vanilla lowers it when the mob has a target and is hurt; the AI target is not wired up, so it answers the targetless value
    public virtual int GetMaxFallDistance() => Mth.Floor(SafeFallDistance);

    //GetRandom the mob's random source, taken from the level when the level is reachable, maps to vanilla getRandom
    public RandomSource GetRandom() => _random ??= (Level as LevelAccessor)?.Random ?? RandomSource.Create();

    public IReadOnlyCollection<EquipmentSlot> GuaranteedDrops => _guaranteedDrops;

    //SetGuaranteedDrop marks one slot as a guaranteed drop, maps to vanilla setGuaranteedDrop
    public void SetGuaranteedDrop(EquipmentSlot slot) => _guaranteedDrops.Add(slot);

    //GetDropChances reads the per-slot equipment drop chances, maps to vanilla getDropChances
    public DropChances GetDropChances() => _dropChances;

    //SetDropChance updates one slot's drop chance, maps to vanilla setDropChance
    public void SetDropChance(EquipmentSlot slot, float dropChance)
        => _dropChances = _dropChances.WithEquipmentChance(slot, dropChance);

    //Equip rolls an equipment table onto the mob, maps to vanilla equip(EquipmentTable)
    public void Equip(EquipmentTable equipment)
    {
        if (Level is not ServerLevel level) return;
        Equip(equipment.Table, level, equipment.SlotDropChances);
    }

    //Equip rolls a loot table onto the mob using the given drop chances, maps to vanilla equip(ResourceKey, Map)
    public void Equip(ResourceKey<NacreCraft.Game.World.Loot.LootTable> lootTable,
        IReadOnlyDictionary<EquipmentSlot, float> dropChances)
    {
        if (Level is not ServerLevel level) return;
        Equip(lootTable, level, dropChances);
    }

    private void Equip(ResourceKey<NacreCraft.Game.World.Loot.LootTable> lootTable, ServerLevel level,
        IReadOnlyDictionary<EquipmentSlot, float> dropChances)
    {
        var parameters = new LootParams.Builder(level)
            .WithParameter(LootContextParams.Origin, Pos)
            .WithParameter(LootContextParams.ThisEntity, this)
            .Create(LootContextParamSets.Equipment);
        ((EquipmentUser)this).Equip(new EquipmentTable(lootTable, dropChances), parameters);
    }

    //DropPreservedEquipment drops equipment flagged as preserved by its chance, maps to vanilla dropPreservedEquipment
    public void DropPreservedEquipment(ServerLevel level) => DropPreservedEquipment(level, _ => true);

    //DropPreservedEquipment drops preserved slots accepted by the predicate, returning slots rejected by it, maps to vanilla dropPreservedEquipment
    public HashSet<EquipmentSlot> DropPreservedEquipment(ServerLevel level, Predicate<ItemStack> shouldDrop)
    {
        var slotsPreventedFromDropping = new HashSet<EquipmentSlot>();
        foreach (var slot in Enum.GetValues<EquipmentSlot>())
        {
            var stack = GetItemBySlot(slot);
            if (stack.IsEmpty()) continue;
            if (!shouldDrop(stack))
            {
                slotsPreventedFromDropping.Add(slot);
                continue;
            }
            if (!_dropChances.IsPreserved(slot)) continue;
            SetItemSlot(slot, ItemStack.Empty);
            SpawnAtLocation(level, stack);
        }
        return slotsPreventedFromDropping;
    }

    //DropEquipment drops each slot on death according to its drop chance or guaranteed flag, maps to vanilla Mob.dropEquipment
    public override void DropEquipment(ServerLevel level)
    {
        var random = level.Random;
        foreach (var slot in Enum.GetValues<EquipmentSlot>())
        {
            var stack = GetItemBySlot(slot);
            if (stack.IsEmpty()) continue;
            var chance = _dropChances.ByEquipmentChance(slot);
            if (!_guaranteedDrops.Contains(slot) && chance <= 1.0f && random.NextFloat() >= chance) continue;
            SetItemSlot(slot, ItemStack.Empty);
            SpawnAtLocation(level, stack);
        }
    }

    //setPersistenceRequired forces this mob to stay when the chunk unloads, maps to vanilla setPersistenceRequired
    public void SetPersistenceRequired() => PersistenceRequired = true;

    //SpawnAnim broadcasts the spawn animation event to clients, maps to vanilla spawnAnim
    public void SpawnAnim()
    {
        if (Level is ServerLevel level) level.BroadcastEntityEvent(this, 20);
    }

    //RemoveWhenFarAway whether the mob may despawn at the given distance, maps to vanilla removeWhenFarAway
    public virtual bool RemoveWhenFarAway(double distSqr) => true;

    //RequiresCustomPersistence whether the mob has extra persistence conditions, maps to vanilla requiresCustomPersistence
    public virtual bool RequiresCustomPersistence() => IsPassenger || GetLeashHolder() is not null;

    //CheckSpawnRules extra spawn checks run after the type's placement rules, maps to vanilla checkSpawnRules
    public virtual bool CheckSpawnRules(ServerLevel level, EntitySpawnReason spawnReason) => true;

    //CheckSpawnObstruction checks liquid and block obstructions around the mob, maps to vanilla checkSpawnObstruction
    public virtual bool CheckSpawnObstruction(ServerLevel level)
    {
        if (ContainsAnyLiquid(level, BoundingBox)) return false;
        var collision = new NacreCraft.Game.World.Phys.Collision.LevelCollisionGetter(level,
            level.MinBuildHeight >> 4, (level.MaxBuildHeight - level.MinBuildHeight) >> 4);
        return collision.IsUnobstructed(this, NacreCraft.Primitives.Phys.Shapes.Create(BoundingBox));
    }

    //ContainsAnyLiquid whether any fluid occupies the box, maps to vanilla Level.containsAnyLiquid
    protected static bool ContainsAnyLiquid(ServerLevel level, NacreCraft.Primitives.AABB box)
    {
        var minX = (int)Math.Floor(box.Min.X);
        var minY = (int)Math.Floor(box.Min.Y);
        var minZ = (int)Math.Floor(box.Min.Z);
        var maxX = (int)Math.Floor(box.Max.X);
        var maxY = (int)Math.Floor(box.Max.Y);
        var maxZ = (int)Math.Floor(box.Max.Z);
        for (var x = minX; x <= maxX; x++)
        for (var y = minY; y <= maxY; y++)
        for (var z = minZ; z <= maxZ; z++)
            if (!level.GetFluidState(new NacreCraft.Primitives.BlockPos(x, y, z)).IsEmpty) return true;
        return false;
    }

    //GetMaxSpawnClusterSize maximum mobs one natural spawn cluster may place, maps to vanilla getMaxSpawnClusterSize
    public virtual int GetMaxSpawnClusterSize() => 4;

    //IsMaxGroupSizeReached whether a group member should stop further same-type spawns, maps to vanilla isMaxGroupSizeReached
    public virtual bool IsMaxGroupSizeReached(int groupSize) => false;

    //LeftHanded whether the mob's main hand is left, maps to vanilla setLeftHanded/isLeftHanded
    public bool LeftHanded { get; private set; }

    public void SetLeftHanded(bool leftHanded) => LeftHanded = leftHanded;

    //ApplyImplicitComponents applies item components such as the custom name and bucket mob variants onto the spawned mob
    //Maps to vanilla Entity.applyImplicitComponents called from EntityType.createDefaultStackConfig
    public virtual void ApplyImplicitComponents(DataComponentGetter components)
    {
        if (components.Get<object>(NacreCraft.Game.World.Items.DataComponents.CUSTOM_NAME)
                is NacreCraft.Network.Chat.Component name
            && !string.IsNullOrEmpty(name.GetString()))
            SetCustomName(name.GetString());
    }

    //FinalizeSpawn applies the common spawn-time randomisation, maps to vanilla Mob.finalizeSpawn
    //NC lacks DifficultyInstance and attribute permanent-modifier persistence, so the follow-range bonus is applied as a transient modifier and the difficulty argument is dropped
    public virtual SpawnGroupData? FinalizeSpawn(ServerLevel level, EntitySpawnReason spawnReason, SpawnGroupData? groupData)
    {
        var random = level.Random;
        var followRange = Attributes?.GetInstance(EntityAttributes.FollowRange);
        if (followRange is not null)
        {
            var bonusId = Identifier.WithDefaultNamespace("random_spawn_bonus");
            if (!followRange.HasModifier(bonusId))
            {
                var amount = (random.NextDouble() - random.NextDouble()) * 0.11485000000000001d;
                followRange.AddTransientModifier(new AttributeModifier(bonusId, amount, AttributeOperation.AddMultipliedBase));
            }
        }
        SetLeftHanded(random.NextFloat() < 0.05f);
        return groupData;
    }

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        tag.PutBoolean("NoAI", NoAi);
        tag.PutBoolean("PersistenceRequired", PersistenceRequired);
        tag.PutBoolean("LeftHanded", LeftHanded);
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        NoAi = tag.GetBooleanOr("NoAI", false);
        PersistenceRequired = tag.GetBooleanOr("PersistenceRequired", false);
        LeftHanded = tag.GetBooleanOr("LeftHanded", false);
    }
}
