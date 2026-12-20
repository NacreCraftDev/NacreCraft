using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Inventory;

namespace NacreCraft.Game.World.Crafting;

//RecipeBookSettings open/filtering flags of the four recipe book types, maps to vanilla net.minecraft.stats.RecipeBookSettings
public sealed class RecipeBookSettings
{
    //TypeSettings open/filtering pair for one recipe book type, maps to vanilla RecipeBookSettings.TypeSettings
    public sealed record TypeSettings(bool Open, bool Filtering)
    {
        public static readonly TypeSettings Default = new(false, false);

        public TypeSettings SetOpen(bool open) => new(open, Filtering);

        public TypeSettings SetFiltering(bool filtering) => new(Open, filtering);
    }

    private TypeSettings _crafting;
    private TypeSettings _furnace;
    private TypeSettings _blastFurnace;
    private TypeSettings _smoker;

    public RecipeBookSettings()
        : this(TypeSettings.Default, TypeSettings.Default, TypeSettings.Default, TypeSettings.Default)
    {
    }

    public RecipeBookSettings(TypeSettings crafting, TypeSettings furnace, TypeSettings blastFurnace,
        TypeSettings smoker)
    {
        _crafting = crafting;
        _furnace = furnace;
        _blastFurnace = blastFurnace;
        _smoker = smoker;
    }

    public TypeSettings GetSettings(RecipeBookType type) => type switch
    {
        RecipeBookType.Crafting => _crafting,
        RecipeBookType.Furnace => _furnace,
        RecipeBookType.BlastFurnace => _blastFurnace,
        RecipeBookType.Smoker => _smoker,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
    };

    public bool IsOpen(RecipeBookType type) => GetSettings(type).Open;

    public void SetOpen(RecipeBookType type, bool open) => UpdateSettings(type, settings => settings.SetOpen(open));

    public bool IsFiltering(RecipeBookType type) => GetSettings(type).Filtering;

    public void SetFiltering(RecipeBookType type, bool filtering)
        => UpdateSettings(type, settings => settings.SetFiltering(filtering));

    public void SetBookSetting(RecipeBookType type, bool open, bool filtering)
    {
        UpdateSettings(type, settings => new TypeSettings(open, filtering));
    }

    public RecipeBookSettings Copy()
        => new(_crafting, _furnace, _blastFurnace, _smoker);

    public void ReplaceFrom(RecipeBookSettings other)
    {
        _crafting = other._crafting;
        _furnace = other._furnace;
        _blastFurnace = other._blastFurnace;
        _smoker = other._smoker;
    }

    //ToData converts to the wire payload record
    public RecipeBookSettingsData ToData() => new(
        _crafting.Open, _crafting.Filtering,
        _furnace.Open, _furnace.Filtering,
        _blastFurnace.Open, _blastFurnace.Filtering,
        _smoker.Open, _smoker.Filtering);

    //FromData converts from the wire payload record
    public static RecipeBookSettings FromData(RecipeBookSettingsData data) => new(
        new TypeSettings(data.CraftingOpen, data.CraftingFiltering),
        new TypeSettings(data.FurnaceOpen, data.FurnaceFiltering),
        new TypeSettings(data.BlastFurnaceOpen, data.BlastFurnaceFiltering),
        new TypeSettings(data.SmokerOpen, data.SmokerFiltering));

    private void UpdateSettings(RecipeBookType type, Func<TypeSettings, TypeSettings> update)
    {
        switch (type)
        {
            case RecipeBookType.Crafting:
                _crafting = update(_crafting);
                break;
            case RecipeBookType.Furnace:
                _furnace = update(_furnace);
                break;
            case RecipeBookType.BlastFurnace:
                _blastFurnace = update(_blastFurnace);
                break;
            case RecipeBookType.Smoker:
                _smoker = update(_smoker);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(type), type, null);
        }
    }
}
