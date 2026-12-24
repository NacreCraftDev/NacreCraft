using NacreCraft.Codec;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.Codec;
using RegSubPredicate = NacreCraft.Registry.EntitySubPredicate;

namespace NacreCraft.Game.Advancements.Predicates.Entity;

//EntityPredicate entity predicate composite, merges several sub-predicates by type name into a single check
//maps to vanilla net.minecraft.advancements.predicates.entity.EntityPredicate
//Vanilla wrap and createContext depend on the loot system, which is not wired up; this only implements checking and combination
public sealed class EntityPredicate
{
    //MapCodec mapping codec from type name to sub-predicate; the value codec is fetched by name from the registry, maps to vanilla MAP_CODEC
    private static readonly Codec<Dictionary<Identifier, RegSubPredicate>> MapCodec =
        Codecs.DispatchedMap(IdentifierCodec.Instance, LookupCodec);

    //Codec persistence codec, maps to vanilla CODEC
    public static readonly Codec<EntityPredicate> Codec = MapCodec.ComapFlatMap(
        parts => DataResult<EntityPredicate>.Success(new EntityPredicate(parts)),
        predicate => new Dictionary<Identifier, RegSubPredicate>(predicate.Parts));

    //Parts the sub-predicate set; keys are type names in the registry
    public IReadOnlyDictionary<Identifier, RegSubPredicate> Parts { get; }

    //_combinedPart the merged single sub-predicate; checking goes through it
    private readonly RegSubPredicate _combinedPart;

    public EntityPredicate(Dictionary<Identifier, RegSubPredicate> parts)
    {
        Parts = parts;
        _combinedPart = Combine(parts);
    }

    //Matches when the entity is non-null it is handed to the merged sub-predicate, maps to vanilla matches
    public bool Matches(ILevelReader? level, Vec3? position, NacreCraft.Registry.Entity? entity)
        => entity is not null && _combinedPart.Matches(entity, level, position);

    //LookupCodec fetches the registered codec from the registry by type name; an unregistered one returns an error codec
    private static Codec<RegSubPredicate> LookupCodec(Identifier typeName)
        => BuiltInRegistries.ENTITY_SUB_PREDICATE_TYPE.GetValue(typeName)
            ?? new UnknownSubPredicateCodec(typeName.ToString());

    //Combine an empty map is always true; a single one is returned directly; multiple are sorted by type priority then conjoined, maps to vanilla combine
    private static RegSubPredicate Combine(Dictionary<Identifier, RegSubPredicate> parts)
    {
        if (parts.Count == 0) return TrueSubPredicate.Instance;
        if (parts.Count == 1) return parts.Values.First();
        var ordered = parts.OrderBy(entry => OrderOf(entry.Key)).Select(entry => entry.Value).ToList();
        return new CompositeSubPredicate(ordered);
    }

    //OrderOf the type predicate first, nested entity lookups next, nbt last, matches vanilla PREDICATE_TYPE_ORDER
    private static int OrderOf(Identifier typeName)
    {
        var path = typeName.Path;
        if (path == "entity_type") return -1;
        if (path is "vehicle" or "passenger" or "targeted_entity" or "type_specific/lightning" or "type_specific/player")
            return 1;
        if (path == "nbt") return 2;
        return 0;
    }

    //Builder composite builder, maps to vanilla Builder
    public sealed class Builder
    {
        private readonly Dictionary<Identifier, RegSubPredicate> _parts = new();

        public static Builder Entity() => new();

        //Put registers a sub-predicate by registry name, maps to vanilla put
        public Builder Put(string typeName, RegSubPredicate predicate)
        {
            _parts[Identifier.Parse(typeName)] = predicate;
            return this;
        }

        //EntityType registers the entity type predicate, maps to vanilla entityType
        public Builder EntityType(EntityTypePredicate predicate) => Put("entity_type", predicate);

        //Tags registers the entity tag predicate, maps to vanilla entity_tags
        public Builder Tags(EntityTagPredicate predicate) => Put("entity_tags", predicate);

        //Flags registers the flags predicate, maps to vanilla flags
        public Builder Flags(EntityFlagsPredicate predicate) => Put("flags", predicate);

        //Nbt registers the NBT predicate, maps to vanilla nbt
        public Builder Nbt(EntityNbtPredicate predicate) => Put("nbt", predicate);

        //Moving registers the moving predicate, maps to vanilla moving
        public Builder Moving(MovementPredicate predicate) => Put("movement", predicate);

        //Distance registers the distance-to-initiator predicate, maps to vanilla distance
        public Builder Distance(DistanceToPlayerPredicate predicate) => Put("distance", predicate);

        //PeriodicTick registers the periodic tick predicate, maps to vanilla periodicTick
        public Builder PeriodicTick(PeriodicEntityTickPredicate predicate) => Put("periodic_tick", predicate);

        //Located registers the entity location predicate, maps to vanilla located
        public Builder Located(LocationPredicate location) => Put("location", new EntityLocationPredicate(location));

        //SteppingOn registers the stepping-on location predicate, maps to vanilla steppingOn
        public Builder SteppingOn(LocationPredicate location) => Put("stepping_on", new SteppingOnPredicate(location));

        //MovementAffectedBy registers the movement affected by predicate, maps to vanilla movementAffectedBy
        public Builder MovementAffectedBy(LocationPredicate location)
            => Put("movement_affected_by", new MovementAffectedByPredicate(location));

        //Equipment registers the equipment predicate, maps to vanilla equipment
        public Builder Equipment(EntityEquipmentPredicate equipment) => Put("equipment", equipment);

        //Effects registers the effects predicate, maps to vanilla effects
        public Builder Effects(EntityEffectsPredicate effects) => Put("effects", effects);

        //Vehicle registers the nested vehicle entity predicate, maps to vanilla vehicle
        public Builder Vehicle(EntityPredicate vehicle) => Put("vehicle", new VehiclePredicate(vehicle));

        //Passenger registers the nested passenger entity predicate, maps to vanilla passenger
        public Builder Passenger(EntityPredicate passenger) => Put("passenger", new PassengerPredicate(passenger));

        //TargetedEntity registers the nested attack target entity predicate, maps to vanilla targetedEntity
        public Builder TargetedEntity(EntityPredicate targetedEntity)
            => Put("targeted_entity", new TargetedEntityPredicate(targetedEntity));

        //Team registers the scoreboard team predicate, maps to vanilla team
        public Builder Team(string team) => Put("team", new TeamPredicate(team));

        //Slots registers the slot contents predicate, maps to vanilla slots
        public Builder Slots(SlotsPredicate slots) => Put("slots", new EntitySlotsPredicate(slots));

        //Components registers the exact data component predicate, maps to vanilla components(DataComponentExactPredicate)
        public Builder Components(DataComponentExactPredicate components)
            => Put("components", new EntityExactDataComponentsPredicate(components));

        //Predicates registers the partial data component predicate map, maps to vanilla components(Map)
        public Builder Predicates(IReadOnlyDictionary<DataComponentPredicate.Type, DataComponentPredicate> predicates)
            => Put("predicates", new EntityPartialComponentsPredicate(predicates));

        //LightningBolt registers the lightning bolt predicate, maps to vanilla lightingBolt
        public Builder LightningBolt(LightningBoltPredicate lightningBolt)
            => Put("type_specific/lightning", lightningBolt);

        //FishingHook registers the fishing hook predicate, maps to vanilla fishingHook
        public Builder FishingHook(FishingHookPredicate fishingHook)
            => Put("type_specific/fishing_hook", fishingHook);

        //Player registers the player predicate, maps to vanilla player
        public Builder Player(PlayerPredicate player) => Put("type_specific/player", player);

        //CubeMob registers the cube mob predicate, maps to vanilla cubeMob
        public Builder CubeMob(CubeMobPredicate cubeMob) => Put("type_specific/cube_mob", cubeMob);

        //Raider registers the raider predicate, maps to vanilla raider
        public Builder Raider(RaiderPredicate raider) => Put("type_specific/raider", raider);

        //Sheep registers the sheep predicate, maps to vanilla sheep
        public Builder Sheep(SheepPredicate sheep) => Put("type_specific/sheep", sheep);

        //Build produces the composite, maps to vanilla build
        public EntityPredicate Build() => new(_parts);
    }
}

//TrueSubPredicate always-true sub-predicate, maps to vanilla EntitySubPredicate.ALWAYS_TRUE
internal sealed class TrueSubPredicate : EntitySubPredicate
{
    //Instance the single instance
    public static readonly TrueSubPredicate Instance = new();

    private TrueSubPredicate() { }

    public bool Matches(NacreCraft.Registry.Entity entity, ILevelReader? level, Vec3? position) => true;
}

//CompositeSubPredicate conjunction of several sub-predicates, maps to vanilla the merge when combine has more than two
internal sealed class CompositeSubPredicate(IReadOnlyList<NacreCraft.Registry.EntitySubPredicate> parts) : EntitySubPredicate
{
    public bool Matches(NacreCraft.Registry.Entity entity, ILevelReader? level, Vec3? position)
    {
        foreach (var part in parts)
            if (!part.Matches(entity, level, position)) return false;
        return true;
    }
}

//UnknownSubPredicateCodec unregistered sub-predicate type; both parsing and encoding error out
internal sealed class UnknownSubPredicateCodec(string typeName) : ScalarCodec<NacreCraft.Registry.EntitySubPredicate>
{
    public override DataResult<NacreCraft.Registry.EntitySubPredicate> Parse<U>(DynamicOps<U> ops, U input)
        => DataResult<NacreCraft.Registry.EntitySubPredicate>.Error(
            () => $"unknown entity sub-predicate type {typeName}");

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, NacreCraft.Registry.EntitySubPredicate value)
        => DataResult<U>.Error(() => $"unknown entity sub-predicate type {typeName}");
}
