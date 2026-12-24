using NacreCraft.Commands;
using NacreCraft.Commands.Builder;
using NacreCraft.Commands.Context;
using NacreCraft.Game.Commands.Arguments;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Level.LevelGen.Structure;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Util;

namespace NacreCraft.Game.Commands;

//LocateCommand locate command, maps to vanilla net.minecraft.server.commands.LocateCommand
public static class LocateCommand
{
    private const int MaxStructureSearchRadius = 100;
    private const int MaxBiomeSearchRadius = 6400;
    private const int BiomeSampleHorizontal = 32;
    private const int BiomeSampleVertical = 64;
    private const int PoiSearchRadius = 256;

    public static void Register(CommandDispatcher<CommandSourceStack> dispatcher)
    {
        var structure = LiteralArgumentBuilder<CommandSourceStack>.Literal("structure")
            .Then(RequiredArgumentBuilder<CommandSourceStack, ResourceOrTagKeyArgument<NacreCraft.Registry.Structure>.Result>
                .Argument("structure", new ResourceOrTagKeyArgument<NacreCraft.Registry.Structure>(BuiltInRegistries.STRUCTURE))
                .Executes(context => LocateStructure(context)));

        var biome = LiteralArgumentBuilder<CommandSourceStack>.Literal("biome")
            .Then(RequiredArgumentBuilder<CommandSourceStack, ResourceOrTagArgument<Biome>.Result>
                .Argument("biome", new ResourceOrTagArgument<Biome>(BuiltInRegistries.BIOME))
                .Executes(context => LocateBiome(context)));

        var poi = LiteralArgumentBuilder<CommandSourceStack>.Literal("poi")
            .Then(RequiredArgumentBuilder<CommandSourceStack, ResourceOrTagArgument<PoiType>.Result>
                .Argument("poi", new ResourceOrTagArgument<PoiType>(BuiltInRegistries.POINT_OF_INTEREST_TYPE))
                .Executes(context => LocatePoi(context)));

        dispatcher.Register(LiteralArgumentBuilder<CommandSourceStack>.Literal("locate")
            .Requires(s => s.HasPermission(2))
            .Then(structure)
            .Then(biome)
            .Then(poi));
    }

    private static int LocateStructure(CommandContext<CommandSourceStack> context)
    {
        var source = (ServerCommandSource)context.GetSource();
        var result = context.GetArgument<ResourceOrTagKeyArgument<NacreCraft.Registry.Structure>.Result>("structure");
        var registry = BuiltInRegistries.STRUCTURE;
        var targets = new List<Holder<NacreCraft.Registry.Structure>>();
        string displayName;
        if (result.Key is { } key)
        {
            var holder = registry.GetHolder(key.Identifier);
            if (holder is not null) targets.Add(holder);
            displayName = key.Identifier.ToString();
        }
        else if (result.Tag is { } tag)
        {
            var set = registry.Get(tag);
            if (set is { IsBound: true }) targets.AddRange(set);
            displayName = "#" + tag.Location;
        }
        else
        {
            source.SendFailure("invalid structure argument");
            return 0;
        }
        if (targets.Count == 0 || source.Level is not { } level)
        {
            source.SendFailure($"no structure found for {displayName}");
            return 0;
        }
        var origin = BlockPosAt(source);
        var nearest = StructureLocator.FindNearestMapStructure(level, targets, origin, MaxStructureSearchRadius, false);
        if (nearest is null)
        {
            source.SendFailure($"no structure found for {displayName}");
            return 0;
        }
        var found = nearest.Value;
        if (result.Tag is not null) displayName += $" ({found.Structure.RegisteredName})";
        var distance = HorizontalDistance(origin, found.Position);
        source.SendSuccess($"located {displayName} at [{found.Position.X}, ~, {found.Position.Z}] ({distance} blocks away)");
        return distance;
    }

    private static int LocateBiome(CommandContext<CommandSourceStack> context)
    {
        var source = (ServerCommandSource)context.GetSource();
        var result = context.GetArgument<ResourceOrTagArgument<Biome>.Result>("biome");
        var targets = new List<Holder<Biome>>();
        string displayName;
        if (result.Element is { } element)
        {
            targets.Add(element);
            displayName = element.RegisteredName;
        }
        else if (result.Tag is { } tag)
        {
            if (tag.IsBound) targets.AddRange(tag);
            displayName = "#" + tag.UnwrapKey()?.Location;
        }
        else
        {
            source.SendFailure("invalid biome argument");
            return 0;
        }
        if (targets.Count == 0 || source.Level is not { } level)
        {
            source.SendFailure($"no biome found for {displayName}");
            return 0;
        }
        var origin = BlockPosAt(source);
        var nearest = LevelLocators.FindClosestBiome3d(level, targets, origin, MaxBiomeSearchRadius,
            BiomeSampleHorizontal, BiomeSampleVertical);
        if (nearest is null)
        {
            source.SendFailure($"no biome found for {displayName}");
            return 0;
        }
        var found = nearest.Value;
        if (result.Tag is not null) displayName += $" ({found.Biome.RegisteredName})";
        var dx = (double)found.Position.X - origin.X;
        var dy = (double)found.Position.Y - origin.Y;
        var dz = (double)found.Position.Z - origin.Z;
        var distance = Mth.Floor(Math.Sqrt(dx * dx + dy * dy + dz * dz));
        source.SendSuccess($"located {displayName} at [{found.Position.X}, {found.Position.Y}, {found.Position.Z}] ({distance} blocks away)");
        return distance;
    }

    private static int LocatePoi(CommandContext<CommandSourceStack> context)
    {
        var source = (ServerCommandSource)context.GetSource();
        var result = context.GetArgument<ResourceOrTagArgument<PoiType>.Result>("poi");
        var displayName = result.Element is { } element
            ? element.RegisteredName
            : "#" + result.Tag?.UnwrapKey()?.Location;
        if (source.Level is not { } level)
        {
            source.SendFailure($"no point of interest found for {displayName}");
            return 0;
        }
        var origin = BlockPosAt(source);
        var nearest = LevelLocators.FindClosestPoiWithType(level, result, origin, PoiSearchRadius);
        if (nearest is null)
        {
            source.SendFailure($"no point of interest found for {displayName}");
            return 0;
        }
        var found = nearest.Value;
        if (result.Tag is not null) displayName += $" ({found.Type.RegisteredName})";
        var distance = HorizontalDistance(origin, found.Position);
        source.SendSuccess($"located {displayName} at [{found.Position.X}, ~, {found.Position.Z}] ({distance} blocks away)");
        return distance;
    }

    private static BlockPos BlockPosAt(ServerCommandSource source)
        => new(Mth.Floor(source.Position.X), Mth.Floor(source.Position.Y), Mth.Floor(source.Position.Z));

    private static int HorizontalDistance(BlockPos origin, BlockPos found)
    {
        var dx = (double)found.X - origin.X;
        var dz = (double)found.Z - origin.Z;
        return Mth.Floor(Math.Sqrt((dx * dx) + (dz * dz)));
    }
}
