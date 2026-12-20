using NacreCraft.Game.World.Entity;
using NacreCraft.Registry;
using RegistrySensorType = NacreCraft.Registry.SensorType<object>;

namespace NacreCraft.Game.World.Entity.Ai.Sensing;

//SensorType registry entry for a sensor factory, maps to vanilla net.minecraft.world.entity.ai.sensing.SensorType
//The non-generic base is the registry element; the generic subclass keeps the concrete sensor type
public class SensorType : RegistrySensorType
{
    public Identifier Id { get; }

    protected SensorType(Identifier id) => Id = id;

    public static void Bootstrap() => _ = Dummy;

    public virtual Sensor Create()
        => throw new NotSupportedException($"{Id} has no sensor implementation yet (species/tag dependency pending P3/P4)");

    private static SensorType<T> Register<T>(string name, Func<T>? factory) where T : Sensor
    {
        var type = new SensorType<T>(Identifier.WithDefaultNamespace(name), factory);
        Registry<RegistrySensorType>.Register(BuiltInRegistries.SENSOR_TYPE, type.Id, type);
        return type;
    }

    public override string ToString() => Id.ToString();

    //--- built-in sensors, vanilla declaration order ---

    public static readonly SensorType<DummySensor> Dummy = Register<DummySensor>("dummy", static () => new DummySensor());
    public static readonly SensorType<NearestItemSensor> NearestItems = Register("nearest_items", static () => new NearestItemSensor());
    public static readonly SensorType<NearestLivingEntitySensor<LivingEntity>> NearestLivingEntities = Register("nearest_living_entities", static () => new NearestLivingEntitySensor<LivingEntity>());
    public static readonly SensorType<PlayerSensor> NearestPlayers = Register("nearest_players", static () => new PlayerSensor());
    public static readonly SensorType<NearestBedSensor> NearestBed = Register("nearest_bed", static () => new NearestBedSensor());
    public static readonly SensorType<HurtBySensor> HurtBy = Register("hurt_by", static () => new HurtBySensor());
    public static readonly SensorType<VillagerHostilesSensor> VillagerHostiles = Register("villager_hostiles", static () => new VillagerHostilesSensor());
    public static readonly SensorType<VillagerBabiesSensor> VillagerBabies = Register("villager_babies", static () => new VillagerBabiesSensor());
    public static readonly SensorType<SecondaryPoiSensor> SecondaryPois = Register("secondary_pois", static () => new SecondaryPoiSensor());
    public static readonly SensorType<GolemSensor> GolemDetected = Register("golem_detected", static () => new GolemSensor());
    public static readonly SensorType<Sensor> ArmadilloScareDetected = Register<Sensor>("armadillo_scare_detected", null);
    public static readonly SensorType<Sensor> PiglinSpecificSensor = Register<Sensor>("piglin_specific_sensor", null);
    public static readonly SensorType<Sensor> PiglinBruteSpecificSensor = Register<Sensor>("piglin_brute_specific_sensor", null);
    public static readonly SensorType<Sensor> HoglinSpecificSensor = Register<Sensor>("hoglin_specific_sensor", null);
    public static readonly SensorType<AdultSensor> NearestAdult = Register("nearest_adult", static () => new AdultSensor());
    public static readonly SensorType<AdultSensorAnyType> NearestAdultAnyType = Register("nearest_adult_any_type", static () => new AdultSensorAnyType());
    public static readonly SensorType<Sensor> AxolotlAttackables = Register<Sensor>("axolotl_attackables", null);
    public static readonly SensorType<TemptingSensor> FoodTemptations = Register("food_temptations", static () => TemptingSensor.ForAnimal());
    public static readonly SensorType<Sensor> FrogTemptations = Register<Sensor>("frog_temptations", null);
    public static readonly SensorType<Sensor> NautilusTemptations = Register<Sensor>("nautilus_temptations", null);
    public static readonly SensorType<Sensor> FrogAttackables = Register<Sensor>("frog_attackables", null);
    public static readonly SensorType<IsInWaterSensor> IsInWater = Register("is_in_water", static () => new IsInWaterSensor());
    public static readonly SensorType<WardenEntitySensor> WardenEntitySensor = Register("warden_entity_sensor", static () => new WardenEntitySensor());
    public static readonly SensorType<BreezeAttackEntitySensor> BreezeAttackEntitySensor = Register("breeze_attack_entity_sensor", static () => new BreezeAttackEntitySensor());
}

//SensorType<T> typed registry element, maps to vanilla SensorType<U>
public sealed class SensorType<T> : SensorType where T : Sensor
{
    private readonly Func<T>? _factory;

    public SensorType(Identifier id, Func<T>? factory) : base(id) => _factory = factory;

    public override Sensor Create()
        => _factory?.Invoke()
           ?? throw new NotSupportedException($"{Id} has no sensor implementation yet (species/tag dependency pending P3/P4)");
}
