using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Items;
using NacreCraft.Registry;
using NacreCraft.Util.Random;

namespace NacreCraft.Game.World.Entity.Animal.Sheep;

//SheepColorSpawnRules the weighted wool color table per biome temperature, maps to vanilla net.minecraft.world.entity.animal.sheep.SheepColorSpawnRules
public static class SheepColorSpawnRules
{
    private static readonly WeightedList<DyeColor> TemperateColors = Build(new[]
    {
        (DyeColor.Black, 5), (DyeColor.Gray, 5), (DyeColor.LightGray, 5), (DyeColor.Brown, 3),
        (DyeColor.White, 82 * 499), (DyeColor.Pink, 82),
    });

    private static readonly WeightedList<DyeColor> WarmColors = Build(new[]
    {
        (DyeColor.Gray, 5), (DyeColor.LightGray, 5), (DyeColor.White, 5), (DyeColor.Black, 3),
        (DyeColor.Brown, 82 * 499), (DyeColor.Pink, 82),
    });

    private static readonly WeightedList<DyeColor> ColdColors = Build(new[]
    {
        (DyeColor.LightGray, 5), (DyeColor.Gray, 5), (DyeColor.White, 5), (DyeColor.Brown, 3),
        (DyeColor.Black, 82 * 499), (DyeColor.Pink, 82),
    });

    private static WeightedList<DyeColor> Build(IReadOnlyList<(DyeColor Color, int Weight)> entries)
    {
        var builder = WeightedList<DyeColor>.Builder();
        foreach (var (color, weight) in entries) builder.Add(color, weight);
        return builder.Build();
    }

    public static DyeColor GetSheepColor(Holder<Biome>? biome, RandomSource random)
    {
        var configuration = GetConfiguration(biome);
        return configuration.GetRandomOrThrow(random);
    }

    private static WeightedList<DyeColor> GetConfiguration(Holder<Biome>? biome)
    {
        if (biome is not null && biome.Is(BiomeTags.SpawnsWarmVariantFarmAnimals)) return WarmColors;
        if (biome is not null && biome.Is(BiomeTags.SpawnsColdVariantFarmAnimals)) return ColdColors;
        return TemperateColors;
    }
}
