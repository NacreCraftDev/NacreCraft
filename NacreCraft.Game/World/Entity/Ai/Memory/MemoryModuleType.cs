using NacreCraft.Game.Util;
using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Ai.Behavior;
using NacreCraft.Game.World.Pathfinder;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using RegistryMemoryModuleType = NacreCraft.Registry.MemoryModuleType<object>;
using Path = NacreCraft.Game.World.Pathfinder.Path;

namespace NacreCraft.Game.World.Entity.Ai.Memory;

//MemoryModuleType key of one memory channel, maps to vanilla net.minecraft.world.entity.ai.memory.MemoryModuleType
//The non-generic base is the registry element type; the generic subclass carries the value type for typed brain access
//Vanilla registers every built-in module in declaration order, and the server's memory codecs use that order for ids
public class MemoryModuleType : RegistryMemoryModuleType
{
    private static bool _bootstrapped;

    public Identifier Id { get; }

    //CanSerialize whether the module has a codec, maps to vanilla canSerialize
    public bool CanSerialize { get; }

    protected MemoryModuleType(Identifier id, bool canSerialize)
    {
        Id = id;
        CanSerialize = canSerialize;
    }

    public static void Bootstrap() => _ = Dummy;

    private static MemoryModuleType<T> Register<T>(string name, bool canSerialize = false)
    {
        var type = new MemoryModuleType<T>(Identifier.WithDefaultNamespace(name), canSerialize);
        Registry<RegistryMemoryModuleType>.Register(BuiltInRegistries.MEMORY_MODULE_TYPE, type.Id, type);
        return type;
    }

    public override string ToString() => Id.ToString();

    //--- built-in modules, vanilla declaration order ---

    public static readonly MemoryModuleType<object> Dummy = Register<object>("dummy");

    public static readonly MemoryModuleType<GlobalPos> Home = Register<GlobalPos>("home", true);
    public static readonly MemoryModuleType<GlobalPos> JobSite = Register<GlobalPos>("job_site", true);
    public static readonly MemoryModuleType<GlobalPos> PotentialJobSite = Register<GlobalPos>("potential_job_site", true);
    public static readonly MemoryModuleType<GlobalPos> MeetingPoint = Register<GlobalPos>("meeting_point", true);
    public static readonly MemoryModuleType<List<GlobalPos>> SecondaryJobSite = Register<List<GlobalPos>>("secondary_job_site");
    public static readonly MemoryModuleType<List<LivingEntity>> NearestLivingEntities = Register<List<LivingEntity>>("mobs");
    public static readonly MemoryModuleType<NearestVisibleLivingEntities> NearestVisibleLivingEntities = Register<NearestVisibleLivingEntities>("visible_mobs");
    public static readonly MemoryModuleType<List<LivingEntity>> VisibleVillagerBabies = Register<List<LivingEntity>>("visible_villager_babies");
    public static readonly MemoryModuleType<List<Player>> NearestPlayers = Register<List<Player>>("nearest_players");
    public static readonly MemoryModuleType<Player> NearestVisiblePlayer = Register<Player>("nearest_visible_player");
    public static readonly MemoryModuleType<Player> NearestVisibleAttackablePlayer = Register<Player>("nearest_visible_targetable_player");
    public static readonly MemoryModuleType<List<Player>> NearestVisibleAttackablePlayers = Register<List<Player>>("nearest_visible_targetable_players");
    public static readonly MemoryModuleType<WalkTarget> WalkTarget = Register<WalkTarget>("walk_target");
    public static readonly MemoryModuleType<PositionTracker> LookTarget = Register<PositionTracker>("look_target");
    public static readonly MemoryModuleType<LivingEntity> AttackTarget = Register<LivingEntity>("attack_target");
    public static readonly MemoryModuleType<bool> AttackCoolingDown = Register<bool>("attack_cooling_down");
    public static readonly MemoryModuleType<LivingEntity> InteractionTarget = Register<LivingEntity>("interaction_target");
    public static readonly MemoryModuleType<AgeableMob> BreedTarget = Register<AgeableMob>("breed_target");
    public static readonly MemoryModuleType<NacreCraft.Registry.Entity> RideTarget = Register<NacreCraft.Registry.Entity>("ride_target");
    public static readonly MemoryModuleType<Path> Path = Register<Path>("path");
    public static readonly MemoryModuleType<HashSet<GlobalPos>> DoorsToClose = Register<HashSet<GlobalPos>>("doors_to_close");
    public static readonly MemoryModuleType<BlockPos> NearestBed = Register<BlockPos>("nearest_bed");
    public static readonly MemoryModuleType<DamageSource> HurtBy = Register<DamageSource>("hurt_by");
    public static readonly MemoryModuleType<LivingEntity> HurtByEntity = Register<LivingEntity>("hurt_by_entity");
    public static readonly MemoryModuleType<LivingEntity> AvoidTarget = Register<LivingEntity>("avoid_target");
    public static readonly MemoryModuleType<LivingEntity> NearestHostile = Register<LivingEntity>("nearest_hostile");
    public static readonly MemoryModuleType<LivingEntity> NearestAttackable = Register<LivingEntity>("nearest_attackable");
    public static readonly MemoryModuleType<GlobalPos> HidingPlace = Register<GlobalPos>("hiding_place");
    public static readonly MemoryModuleType<long> HeardBellTime = Register<long>("heard_bell_time");
    public static readonly MemoryModuleType<long> CantReachWalkTargetSince = Register<long>("cant_reach_walk_target_since");
    public static readonly MemoryModuleType<bool> GolemDetectedRecently = Register<bool>("golem_detected_recently", true);
    public static readonly MemoryModuleType<bool> DangerDetectedRecently = Register<bool>("danger_detected_recently", true);
    public static readonly MemoryModuleType<long> LastSlept = Register<long>("last_slept", true);
    public static readonly MemoryModuleType<long> LastWoken = Register<long>("last_woken", true);
    public static readonly MemoryModuleType<long> LastWorkedAtPoi = Register<long>("last_worked_at_poi", true);
    public static readonly MemoryModuleType<LivingEntity> NearestVisibleAdult = Register<LivingEntity>("nearest_visible_adult");
    public static readonly MemoryModuleType<ItemEntity> NearestVisibleWantedItem = Register<ItemEntity>("nearest_visible_wanted_item");
    public static readonly MemoryModuleType<Mob> NearestVisibleNemesis = Register<Mob>("nearest_visible_nemesis");
    public static readonly MemoryModuleType<int> PlayDeadTicks = Register<int>("play_dead_ticks", true);
    public static readonly MemoryModuleType<Player> TemptingPlayer = Register<Player>("tempting_player");
    public static readonly MemoryModuleType<int> TemptationCooldownTicks = Register<int>("temptation_cooldown_ticks", true);
    public static readonly MemoryModuleType<int> GazeCooldownTicks = Register<int>("gaze_cooldown_ticks", true);
    public static readonly MemoryModuleType<bool> IsTempted = Register<bool>("is_tempted", true);
    public static readonly MemoryModuleType<int> LongJumpCooldownTicks = Register<int>("long_jump_cooling_down", true);
    public static readonly MemoryModuleType<bool> LongJumpMidJump = Register<bool>("long_jump_mid_jump");
    public static readonly MemoryModuleType<bool> HasHuntingCooldown = Register<bool>("has_hunting_cooldown", true);
    public static readonly MemoryModuleType<int> RamCooldownTicks = Register<int>("ram_cooldown_ticks", true);
    public static readonly MemoryModuleType<Vec3> RamTarget = Register<Vec3>("ram_target");
    public static readonly MemoryModuleType<Unit> IsInWater = Register<Unit>("is_in_water", true);
    public static readonly MemoryModuleType<Unit> IsPregnant = Register<Unit>("is_pregnant", true);
    public static readonly MemoryModuleType<bool> IsPanicking = Register<bool>("is_panicking", true);
    public static readonly MemoryModuleType<List<Guid>> UnreachableTongueTargets = Register<List<Guid>>("unreachable_tongue_targets");
    public static readonly MemoryModuleType<HashSet<GlobalPos>> VisitedBlockPositions = Register<HashSet<GlobalPos>>("visited_block_positions");
    public static readonly MemoryModuleType<HashSet<GlobalPos>> UnreachableTransportBlockPositions = Register<HashSet<GlobalPos>>("unreachable_transport_block_positions");
    public static readonly MemoryModuleType<int> TransportItemsCooldownTicks = Register<int>("transport_items_cooldown_ticks");
    public static readonly MemoryModuleType<int> ChargeCooldownTicks = Register<int>("charge_cooldown_ticks", true);
    public static readonly MemoryModuleType<int> AttackTargetCooldown = Register<int>("attack_target_cooldown", true);
    public static readonly MemoryModuleType<int> SpearFleeingTime = Register<int>("spear_fleeing_time");
    public static readonly MemoryModuleType<Vec3> SpearFleeingPosition = Register<Vec3>("spear_fleeing_position");
    public static readonly MemoryModuleType<Vec3> SpearChargePosition = Register<Vec3>("spear_charge_position");
    public static readonly MemoryModuleType<int> SpearEngageTime = Register<int>("spear_engage_time");
    public static readonly MemoryModuleType<object> SpearStatus = Register<object>("spear_status");
    public static readonly MemoryModuleType<Guid> AngryAt = Register<Guid>("angry_at", true);
    public static readonly MemoryModuleType<bool> UniversalAnger = Register<bool>("universal_anger", true);
    public static readonly MemoryModuleType<bool> AdmiringItem = Register<bool>("admiring_item", true);
    public static readonly MemoryModuleType<int> TimeTryingToReachAdmireItem = Register<int>("time_trying_to_reach_admire_item");
    public static readonly MemoryModuleType<bool> DisableWalkToAdmireItem = Register<bool>("disable_walk_to_admire_item");
    public static readonly MemoryModuleType<bool> AdmiringDisabled = Register<bool>("admiring_disabled", true);
    public static readonly MemoryModuleType<bool> HuntedRecently = Register<bool>("hunted_recently", true);
    public static readonly MemoryModuleType<BlockPos> CelebrateLocation = Register<BlockPos>("celebrate_location");
    public static readonly MemoryModuleType<bool> Dancing = Register<bool>("dancing");
    public static readonly MemoryModuleType<object> NearestVisibleHuntableHoglin = Register<object>("nearest_visible_huntable_hoglin");
    public static readonly MemoryModuleType<object> NearestVisibleBabyHoglin = Register<object>("nearest_visible_baby_hoglin");
    public static readonly MemoryModuleType<Player> NearestTargetablePlayerNotWearingGold = Register<Player>("nearest_targetable_player_not_wearing_gold");
    public static readonly MemoryModuleType<List<LivingEntity>> NearbyAdultPiglins = Register<List<LivingEntity>>("nearby_adult_piglins");
    public static readonly MemoryModuleType<List<LivingEntity>> NearestVisibleAdultPiglins = Register<List<LivingEntity>>("nearest_visible_adult_piglins");
    public static readonly MemoryModuleType<List<LivingEntity>> NearestVisibleAdultHoglins = Register<List<LivingEntity>>("nearest_visible_adult_hoglins");
    public static readonly MemoryModuleType<LivingEntity> NearestVisibleAdultPiglin = Register<LivingEntity>("nearest_visible_adult_piglin");
    public static readonly MemoryModuleType<LivingEntity> NearestVisibleZombified = Register<LivingEntity>("nearest_visible_zombified");
    public static readonly MemoryModuleType<int> VisibleAdultPiglinCount = Register<int>("visible_adult_piglin_count");
    public static readonly MemoryModuleType<int> VisibleAdultHoglinCount = Register<int>("visible_adult_hoglin_count");
    public static readonly MemoryModuleType<Player> NearestPlayerHoldingWantedItem = Register<Player>("nearest_player_holding_wanted_item");
    public static readonly MemoryModuleType<bool> AteRecently = Register<bool>("ate_recently");
    public static readonly MemoryModuleType<BlockPos> NearestRepellent = Register<BlockPos>("nearest_repellent");
    public static readonly MemoryModuleType<bool> Pacified = Register<bool>("pacified");
    public static readonly MemoryModuleType<LivingEntity> RoarTarget = Register<LivingEntity>("roar_target");
    public static readonly MemoryModuleType<BlockPos> DisturbanceLocation = Register<BlockPos>("disturbance_location");
    public static readonly MemoryModuleType<Unit> RecentProjectile = Register<Unit>("recent_projectile", true);
    public static readonly MemoryModuleType<Unit> IsSniffing = Register<Unit>("is_sniffing", true);
    public static readonly MemoryModuleType<Unit> IsEmerging = Register<Unit>("is_emerging", true);
    public static readonly MemoryModuleType<Unit> RoarSoundDelay = Register<Unit>("roar_sound_delay", true);
    public static readonly MemoryModuleType<Unit> DigCooldown = Register<Unit>("dig_cooldown", true);
    public static readonly MemoryModuleType<Unit> RoarSoundCooldown = Register<Unit>("roar_sound_cooldown", true);
    public static readonly MemoryModuleType<Unit> SniffCooldown = Register<Unit>("sniff_cooldown", true);
    public static readonly MemoryModuleType<Unit> TouchCooldown = Register<Unit>("touch_cooldown", true);
    public static readonly MemoryModuleType<Unit> VibrationCooldown = Register<Unit>("vibration_cooldown", true);
    public static readonly MemoryModuleType<Unit> SonicBoomCooldown = Register<Unit>("sonic_boom_cooldown", true);
    public static readonly MemoryModuleType<Unit> SonicBoomSoundCooldown = Register<Unit>("sonic_boom_sound_cooldown", true);
    public static readonly MemoryModuleType<Unit> SonicBoomSoundDelay = Register<Unit>("sonic_boom_sound_delay", true);
    public static readonly MemoryModuleType<Guid> LikedPlayer = Register<Guid>("liked_player", true);
    public static readonly MemoryModuleType<GlobalPos> LikedNoteblockPosition = Register<GlobalPos>("liked_noteblock", true);
    public static readonly MemoryModuleType<int> LikedNoteblockCooldownTicks = Register<int>("liked_noteblock_cooldown_ticks", true);
    public static readonly MemoryModuleType<int> ItemPickupCooldownTicks = Register<int>("item_pickup_cooldown_ticks", true);
    public static readonly MemoryModuleType<List<GlobalPos>> SnifferExploredPositions = Register<List<GlobalPos>>("sniffer_explored_positions", true);
    public static readonly MemoryModuleType<BlockPos> SnifferSniffingTarget = Register<BlockPos>("sniffer_sniffing_target");
    public static readonly MemoryModuleType<bool> SnifferDigging = Register<bool>("sniffer_digging");
    public static readonly MemoryModuleType<bool> SnifferHappy = Register<bool>("sniffer_happy");
    public static readonly MemoryModuleType<Unit> BreezeJumpCooldown = Register<Unit>("breeze_jump_cooldown", true);
    public static readonly MemoryModuleType<Unit> BreezeShoot = Register<Unit>("breeze_shoot", true);
    public static readonly MemoryModuleType<Unit> BreezeShootCharging = Register<Unit>("breeze_shoot_charging", true);
    public static readonly MemoryModuleType<Unit> BreezeShootRecovering = Register<Unit>("breeze_shoot_recover", true);
    public static readonly MemoryModuleType<Unit> BreezeShootCooldown = Register<Unit>("breeze_shoot_cooldown", true);
    public static readonly MemoryModuleType<Unit> BreezeJumpInhaling = Register<Unit>("breeze_jump_inhaling", true);
    public static readonly MemoryModuleType<BlockPos> BreezeJumpTarget = Register<BlockPos>("breeze_jump_target", true);
    public static readonly MemoryModuleType<Unit> BreezeLeavingWater = Register<Unit>("breeze_leaving_water", true);
}

//MemoryModuleType<T> typed registry element, maps to vanilla MemoryModuleType<U>
public sealed class MemoryModuleType<T> : MemoryModuleType
{
    public MemoryModuleType(Identifier id, bool canSerialize = false) : base(id, canSerialize)
    {
    }
}
