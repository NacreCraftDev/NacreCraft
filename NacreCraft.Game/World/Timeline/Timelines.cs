using NacreCraft.Game.World.Clock;
using NacreCraft.Registry;
using NacreCraft.Registry.Environment;
using NacreCraft.Util;

namespace NacreCraft.Game.World.Timeline;

//Timelines built-in timelines, maps to vanilla net.minecraft.world.timeline.Timelines
//Registration order follows lexicographic order to match SynchronizedRegistryData.Timeline and keep network ids aligned
//The trailing Timeline namespace segment shadows the same-named type, so all references use the fully qualified name, following the Block/Entity convention
public static class Timelines
{
    public static readonly ResourceKey<NacreCraft.Registry.Timeline> OVERWORLD_DAY = Key("day");
    public static readonly ResourceKey<NacreCraft.Registry.Timeline> MOON = Key("moon");
    public static readonly ResourceKey<NacreCraft.Registry.Timeline> VILLAGER_SCHEDULE = Key("villager_schedule");
    public static readonly ResourceKey<NacreCraft.Registry.Timeline> EARLY_GAME = Key("early_game");

    //MoonPhaseCount moon phase period, 8 moon phases, maps to vanilla MoonPhase.COUNT
    private const int MoonPhaseCount = 8;

    //NightSkyLightColor sky light color at night, maps to vanilla Timelines.NIGHT_SKY_LIGHT_COLOR
    public static readonly int NightSkyLightColor = Argb.ColorFromFloat(1.0f, 0.48f, 0.48f, 1.0f);

    public static void Bootstrap()
    {
        var overworldClock = WorldClocks.OverworldHolder
            ?? throw new InvalidOperationException("WorldClocks.Bootstrap must run before Timelines.Bootstrap");
        //day main day-night cycle, 24000 tick, four visible time markers for time set suggestions
        Registry<NacreCraft.Registry.Timeline>.RegisterForHolder(BuiltInRegistries.TIMELINE, OVERWORLD_DAY, new NacreCraft.Registry.Timeline(
            overworldClock, 24000, new Dictionary<ResourceKey<ClockTimeMarker>, NacreCraft.Registry.Timeline.TimeMarkerInfo>
            {
                [ClockTimeMarkers.DAY] = new(1000, true),
                [ClockTimeMarkers.NOON] = new(6000, true),
                [ClockTimeMarkers.NIGHT] = new(13000, true),
                [ClockTimeMarkers.MIDNIGHT] = new(18000, true),
                [ClockTimeMarkers.WAKE_UP_FROM_SLEEP] = new(0, false),
                [ClockTimeMarkers.ROLL_VILLAGE_SIEGE] = new(18000, false),
            }));
        //early_game start decision line, no period
        Registry<NacreCraft.Registry.Timeline>.RegisterForHolder(BuiltInRegistries.TIMELINE, EARLY_GAME, new NacreCraft.Registry.Timeline(overworldClock, null));
        //moon moon phase cycle, 192000 tick; surface slime spawn chance follows the moon brightness
        var moonTracks = new Dictionary<object, object>
        {
            [EnvironmentAttributes.SurfaceSlimeSpawnChance] = new AttributeTrack<float>(
                AttributeModifier.FloatLibrary[AttributeModifier.OperationId.Maximum],
                BuildSurfaceSlimeTrack())
        };
        Registry<NacreCraft.Registry.Timeline>.RegisterForHolder(BuiltInRegistries.TIMELINE, MOON,
            new NacreCraft.Registry.Timeline(overworldClock, 24000 * MoonPhaseCount, null, moonTracks));
        //villager_schedule villager schedule cycle, 24000 tick
        Registry<NacreCraft.Registry.Timeline>.RegisterForHolder(BuiltInRegistries.TIMELINE, VILLAGER_SCHEDULE, new NacreCraft.Registry.Timeline(overworldClock, 24000));
    }

    //BuildSurfaceSlimeTrack builds the moon phase keyframe track for surface slime spawn chance, maps to vanilla Timelines moon modifier track
    private static KeyframeTrack<object> BuildSurfaceSlimeTrack()
    {
        var builder = new KeyframeTrack<object>.Builder().SetEasing(EasingType.ConstantType);
        foreach (var phase in Enum.GetValues<MoonPhase>())
            builder.AddKeyframe(phase.StartTick(),
                NacreCraft.Game.World.Level.LevelGen.Dimension.DimensionType.MOON_BRIGHTNESS_PER_PHASE[phase.Index()] * 0.5f);
        return builder.Build();
    }

    private static ResourceKey<NacreCraft.Registry.Timeline> Key(string id)
        => ResourceKey<NacreCraft.Registry.Timeline>.Create(Registries.TIMELINE, Identifier.WithDefaultNamespace(id));
}
