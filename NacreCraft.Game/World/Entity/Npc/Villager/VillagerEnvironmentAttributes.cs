using NacreCraft.Game.World.Attribute;
using NacreCraft.Registry;
using NacreCraft.Registry.Environment;
using Activity = NacreCraft.Game.World.Entity.Ai.Activity;

namespace NacreCraft.Game.World.Entity.Npc.Villager;

//VillagerEnvironmentAttributes villager schedule environment attributes, maps to EnvironmentAttributes.VILLAGER_ACTIVITY
public static class VillagerEnvironmentAttributes
{
    public static readonly EnvironmentAttribute<Activity> VillagerActivity =
        EnvironmentAttribute<Activity>.CreateBuilder(AttributeTypes.ActivityType)
            .DefaultValue(Activity.Idle).Build();

    public static readonly EnvironmentAttribute<Activity> BabyVillagerActivity =
        EnvironmentAttribute<Activity>.CreateBuilder(AttributeTypes.ActivityType)
            .DefaultValue(Activity.Idle).Build();

    private static bool _registered;

    public static void RegisterAll()
    {
        if (_registered) return;
        _registered = true;
        Activity.Bootstrap();
        Register(VillagerActivity, "gameplay/villager_activity");
        Register(BabyVillagerActivity, "gameplay/baby_villager_activity");
    }

    private static void Register(EnvironmentAttribute<Activity> attribute, string name)
    {
        var id = Identifier.WithDefaultNamespace(name);
        if (BuiltInRegistries.ENVIRONMENT_ATTRIBUTE.ContainsKey(id)) return;
        Registry<IEnvironmentAttribute>.Register(BuiltInRegistries.ENVIRONMENT_ATTRIBUTE,
            ResourceKey<IEnvironmentAttribute>.Create(Registries.ENVIRONMENT_ATTRIBUTE, id), attribute);
    }
}

//VillagerSchedule villager activity keyframes, maps the villager_schedule timeline tracks
public static class VillagerSchedule
{
    private static readonly (int Ticks, Activity Activity)[] AdultKeyframes =
    {
        (10, Activity.Idle),
        (2000, Activity.Work),
        (9000, Activity.Meet),
        (11000, Activity.Idle),
        (12000, Activity.Rest),
    };

    private static readonly (int Ticks, Activity Activity)[] BabyKeyframes =
    {
        (10, Activity.Idle),
        (3000, Activity.Play),
        (6000, Activity.Idle),
        (10000, Activity.Play),
        (12000, Activity.Rest),
    };

    //GetActivity samples the keyframes for the current day time, maps to the villager_schedule timeline
    public static Activity GetActivity(long dayTime, bool baby)
    {
        var tick = (int)(dayTime % 24000);
        if (tick < 0) tick += 24000;
        var keyframes = baby ? BabyKeyframes : AdultKeyframes;
        var result = Activity.Idle;
        foreach (var (at, activity) in keyframes)
        {
            if (tick < at) break;
            result = activity;
        }
        return result;
    }
}
