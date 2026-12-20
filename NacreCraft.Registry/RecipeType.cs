namespace NacreCraft.Registry;

//RecipeType generic recipe type, maps to vanilla net.minecraft.world.item.crafting.RecipeType<T>
//Each instance is a registry element carrying its own id and registry holder; the built-in types are declared on RecipeTypes
//NC recipes expose their serializer id as a string, so T is kept as a compatibility type parameter and the built-ins use object
public class RecipeType<T> where T : class
{
    //Id registry name of this type
    public Identifier Id { get; }

    //BuiltInRegistryHolder registry holder for built-in types; null for unregistered standalone typed instances
    public Reference<RecipeType<T>>? BuiltInRegistryHolder { get; internal set; }

    public RecipeType(Identifier id) => Id = id;

    //Holder alias exposing the built-in registry holder through the Holder abstraction
    public Holder<RecipeType<T>>? Holder => BuiltInRegistryHolder;

    public override string ToString() => Id.Path;
}

//RecipeTypes built-in recipe type registry elements, maps to vanilla net.minecraft.world.item.crafting.RecipeType constants
//Declared in vanilla registration order; touching any field registers all seven into BuiltInRegistries.RECIPE_TYPE
public static class RecipeTypes
{
    public const string CraftingId = "crafting";
    public const string SmeltingId = "smelting";
    public const string BlastingId = "blasting";
    public const string SmokingId = "smoking";
    public const string CampfireCookingId = "campfire_cooking";
    public const string StonecuttingId = "stonecutting";
    public const string SmithingId = "smithing";

    public static readonly RecipeType<object> Crafting = Register(CraftingId);
    public static readonly RecipeType<object> Smelting = Register(SmeltingId);
    public static readonly RecipeType<object> Blasting = Register(BlastingId);
    public static readonly RecipeType<object> Smoking = Register(SmokingId);
    public static readonly RecipeType<object> CampfireCooking = Register(CampfireCookingId);
    public static readonly RecipeType<object> Stonecutting = Register(StonecuttingId);
    public static readonly RecipeType<object> Smithing = Register(SmithingId);

    private static readonly IReadOnlyList<RecipeType<object>> AllTypes = new[]
    {
        Crafting, Smelting, Blasting, Smoking, CampfireCooking, Stonecutting, Smithing,
    };

    //All all built-in recipe types in vanilla order
    public static IReadOnlyList<RecipeType<object>> All => AllTypes;

    //Bootstrap forces the static initialization so all built-in types register before the registries freeze
    public static void Bootstrap() => _ = Crafting;

    //Get looks up a built-in recipe type by its registry name
    public static RecipeType<object>? Get(Identifier id)
        => BuiltInRegistries.RECIPE_TYPE.GetValue(id);

    //Get by path in the default namespace
    public static RecipeType<object>? Get(string path)
        => Get(Identifier.WithDefaultNamespace(StripNamespace(path)));

    //ResolveSerializerId maps a recipe serializer id (the value in JSON "type") to its recipe type
    //NC recipes keep the serializer id in Type, while vanilla RecipeType is a separate registry element
    public static RecipeType<object>? ResolveSerializerId(string serializerId)
    {
        var id = StripNamespace(serializerId);
        return id switch
        {
            "crafting_shaped" or "crafting_shapeless" or "crafting_dye" or "crafting_imbue"
                or "crafting_transmute" or "crafting_decorated_pot"
                or "crafting_special_bookcloning" or "crafting_special_mapextending"
                or "crafting_special_firework_rocket" or "crafting_special_firework_star"
                or "crafting_special_firework_star_fade" or "crafting_special_bannerduplicate"
                or "crafting_special_shielddecoration" or "crafting_special_repairitem" => Crafting,
            SmeltingId => Smelting,
            BlastingId => Blasting,
            SmokingId => Smoking,
            CampfireCookingId => CampfireCooking,
            StonecuttingId => Stonecutting,
            "smithing_transform" or "smithing_trim" => Smithing,
            _ => Get(id),
        };
    }

    private static string StripNamespace(string id)
    {
        var colon = id.IndexOf(':');
        return colon >= 0 ? id[(colon + 1)..] : id;
    }

    //Register creates and registers a recipe type under the default namespace; returns the existing entry on duplicate
    public static RecipeType<object> Register(string path)
    {
        var id = Identifier.WithDefaultNamespace(path);
        if (BuiltInRegistries.RECIPE_TYPE.GetValue(id) is { } existing) return existing;
        var type = new RecipeType<object>(id);
        var holder = Registry<RecipeType<object>>.RegisterForHolder(BuiltInRegistries.RECIPE_TYPE, id, type);
        type.BuiltInRegistryHolder = holder;
        return type;
    }
}

//RecipeType non-generic built-in constant facade, maps to the static constants of vanilla net.minecraft.world.item.crafting.RecipeType
public static class RecipeType
{
    public static readonly RecipeType<object> Crafting = RecipeTypes.Crafting;
    public static readonly RecipeType<object> Smelting = RecipeTypes.Smelting;
    public static readonly RecipeType<object> Blasting = RecipeTypes.Blasting;
    public static readonly RecipeType<object> Smoking = RecipeTypes.Smoking;
    public static readonly RecipeType<object> CampfireCooking = RecipeTypes.CampfireCooking;
    public static readonly RecipeType<object> Stonecutting = RecipeTypes.Stonecutting;
    public static readonly RecipeType<object> Smithing = RecipeTypes.Smithing;

    //All all built-in recipe types in vanilla order
    public static IReadOnlyList<RecipeType<object>> All => RecipeTypes.All;

    //Bootstrap registers all built-in types
    public static void Bootstrap() => RecipeTypes.Bootstrap();

    //Get looks up a recipe type by its registry name
    public static RecipeType<object>? Get(Identifier id) => RecipeTypes.Get(id);

    //Get by path in the default namespace
    public static RecipeType<object>? Get(string path) => RecipeTypes.Get(path);

    //ResolveSerializerId maps a recipe serializer id to its recipe type
    public static RecipeType<object>? ResolveSerializerId(string serializerId)
        => RecipeTypes.ResolveSerializerId(serializerId);

    //Register creates and registers a recipe type under the default namespace
    public static RecipeType<object> Register(string path) => RecipeTypes.Register(path);
}
