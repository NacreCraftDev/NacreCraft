using NacreCraft.Registry;
using RegistryActivity = NacreCraft.Registry.Activity;

namespace NacreCraft.Game.World.Entity.Ai;

//Activity one named brain activity such as idle, work or panic, maps to vanilla net.minecraft.world.entity.schedule.Activity
//Activities are registry elements; a brain enables a set of them and switches the active one as its schedule changes
public sealed class Activity : RegistryActivity
{
    private static bool _bootstrapped;

    public Identifier Id { get; }

    private Activity(Identifier id) => Id = id;

    public static void Bootstrap() => _ = Core;

    private static Activity Register(string name)
    {
        var activity = new Activity(Identifier.WithDefaultNamespace(name));
        Registry<RegistryActivity>.Register(BuiltInRegistries.ACTIVITY, activity.Id, activity);
        return activity;
    }

    public override string ToString() => Id.ToString();

    //--- built-in activities, vanilla declaration order ---

    public static readonly Activity Core = Register("core");
    public static readonly Activity Idle = Register("idle");
    public static readonly Activity Work = Register("work");
    public static readonly Activity Play = Register("play");
    public static readonly Activity Rest = Register("rest");
    public static readonly Activity Meet = Register("meet");
    public static readonly Activity Panic = Register("panic");
    public static readonly Activity Raid = Register("raid");
    public static readonly Activity PreRaid = Register("pre_raid");
    public static readonly Activity Hide = Register("hide");
    public static readonly Activity Fight = Register("fight");
    public static readonly Activity Celebrate = Register("celebrate");
    public static readonly Activity AdmireItem = Register("admire_item");
    public static readonly Activity Avoid = Register("avoid");
    public static readonly Activity Ride = Register("ride");
    public static readonly Activity PlayDead = Register("play_dead");
    public static readonly Activity LongJump = Register("long_jump");
    public static readonly Activity Ram = Register("ram");
    public static readonly Activity Tongue = Register("tongue");
    public static readonly Activity Swim = Register("swim");
    public static readonly Activity LaySpawn = Register("lay_spawn");
    public static readonly Activity Sniff = Register("sniff");
    public static readonly Activity Investigate = Register("investigate");
    public static readonly Activity Roar = Register("roar");
    public static readonly Activity Emerge = Register("emerge");
    public static readonly Activity Dig = Register("dig");
}
