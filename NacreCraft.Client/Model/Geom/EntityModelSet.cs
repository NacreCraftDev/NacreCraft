using NacreCraft.Client.Model.Geom;
using NacreCraft.Registry;

namespace NacreCraft.Client.Model.Geom;

//EntityModelSet holds every baked model layer, maps to vanilla net.minecraft.client.model.geom.EntityModelSet
//Renderers bake their layers once here instead of rebuilding the part tree for every entity instance
public sealed class EntityModelSet
{
    private readonly Dictionary<ModelLayerLocation, ModelPart> _roots = new();

    public int Count => _roots.Count;

    //Register bakes a layer once; a duplicate registration keeps the first root like vanilla's map
    public ModelPart Register(ModelLayerLocation location, LayerDefinition definition)
    {
        if (_roots.TryGetValue(location, out var existing)) return existing;
        _roots[location] = definition.Root;
        return definition.Root;
    }

    public ModelPart BakeLayer(ModelLayerLocation location)
        => _roots.TryGetValue(location, out var root)
            ? root
            : throw new KeyNotFoundException($"Model layer not loaded: {location}");
}

//ModelLayers baked layer identifiers, maps to vanilla net.minecraft.client.model.geom.ModelLayers
public static class ModelLayers
{
    private static readonly Identifier Main = Identifier.WithDefaultNamespace("main");

    public static readonly ModelLayerLocation Player = Create("player");
    public static readonly ModelLayerLocation Zombie = Create("zombie");
    public static readonly ModelLayerLocation ZombieBaby = Create("zombie_baby");
    public static readonly ModelLayerLocation Drowned = Create("drowned");
    public static readonly ModelLayerLocation DrownedOuter = new(Identifier.WithDefaultNamespace("drowned"), "outer");
    public static readonly ModelLayerLocation DrownedBaby = Create("drowned_baby");
    public static readonly ModelLayerLocation DrownedBabyOuter = new(Identifier.WithDefaultNamespace("drowned_baby"), "outer");
    public static readonly ModelLayerLocation ZombieVillager = Create("zombie_villager");
    public static readonly ModelLayerLocation ZombieVillagerBaby = Create("zombie_villager_baby");
    public static readonly ModelLayerLocation ZombifiedPiglin = Create("zombified_piglin");
    public static readonly ModelLayerLocation ZombifiedPiglinBaby = Create("zombified_piglin_baby");
    public static readonly ModelLayerLocation Skeleton = Create("skeleton");
    public static readonly ModelLayerLocation Stray = Create("stray");
    public static readonly ModelLayerLocation StrayOuter = new(Identifier.WithDefaultNamespace("stray"), "outer");
    public static readonly ModelLayerLocation Creeper = Create("creeper");
    public static readonly ModelLayerLocation Cow = Create("cow");
    public static readonly ModelLayerLocation CowBaby = Create("cow_baby");
    public static readonly ModelLayerLocation ColdCow = Create("cold_cow");
    public static readonly ModelLayerLocation WarmCow = Create("warm_cow");
    public static readonly ModelLayerLocation Mooshroom = Create("mooshroom");
    public static readonly ModelLayerLocation Pig = Create("pig");
    public static readonly ModelLayerLocation PigBaby = Create("pig_baby");
    public static readonly ModelLayerLocation ColdPig = Create("cold_pig");
    public static readonly ModelLayerLocation Sheep = Create("sheep");
    public static readonly ModelLayerLocation SheepBaby = Create("sheep_baby");
    public static readonly ModelLayerLocation SheepWool = new(Identifier.WithDefaultNamespace("sheep"), "wool");
    public static readonly ModelLayerLocation SheepBabyWool = new(Identifier.WithDefaultNamespace("sheep_baby"), "wool");
    public static readonly ModelLayerLocation Chicken = Create("chicken");
    public static readonly ModelLayerLocation ChickenBaby = Create("chicken_baby");
    public static readonly ModelLayerLocation ColdChicken = Create("cold_chicken");
    public static readonly ModelLayerLocation Spider = Create("spider");
    public static readonly ModelLayerLocation ArmorStand = Create("armor_stand");
    public static readonly ModelLayerLocation LeashKnot = Create("leash_knot");
    public static readonly ModelLayerLocation Arrow = Create("arrow");
    public static readonly ModelLayerLocation Minecart = Create("minecart");
    public static readonly ModelLayerLocation Slime = Create("slime");
    public static readonly ModelLayerLocation SlimeOuter = new(Identifier.WithDefaultNamespace("slime"), "outer");
    public static readonly ModelLayerLocation Villager = Create("villager");
    public static readonly ModelLayerLocation VillagerBaby = Create("villager_baby");
    public static readonly ModelLayerLocation Silverfish = Create("silverfish");
    public static readonly ModelLayerLocation Squid = Create("squid");
    public static readonly ModelLayerLocation SquidBaby = Create("squid_baby");
    public static readonly ModelLayerLocation PolarBear = Create("polar_bear");
    public static readonly ModelLayerLocation PolarBearBaby = Create("polar_bear_baby");
    public static readonly ModelLayerLocation Endermite = Create("endermite");
    public static readonly ModelLayerLocation Bogged = Create("bogged");
    public static readonly ModelLayerLocation Parched = Create("parched");

    public static ModelLayerLocation Create(string model)
        => new(Identifier.WithDefaultNamespace(model), Main.Path);
}
