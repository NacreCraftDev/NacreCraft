using NacreCraft.Codec;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Entity;

//Pose the body pose an entity is in, maps to vanilla net.minecraft.world.entity.Pose
//Only the poses the current entity behaviors use are declared; more are added when their consumers land
public enum Pose
{
    Standing,
    Sleeping,
    FallFlying,
    Swimming,
    SpinAttack,
    Crouching,
    Dying,
    Sitting,
    LongJumping,
    Sliding,
    Shooting,
    Inhaling,
}

//PoseExtensions serialized-name and codec helpers, maps to vanilla Pose's StringRepresentable implementation
public static class PoseExtensions
{
    public static string GetSerializedName(this Pose pose) => pose switch
    {
        Pose.Standing => "standing",
        Pose.Sleeping => "sleeping",
        Pose.FallFlying => "fall_flying",
        Pose.Swimming => "swimming",
        Pose.SpinAttack => "spin_attack",
        Pose.Crouching => "crouching",
        Pose.Dying => "dying",
        Pose.Sitting => "sitting",
        Pose.LongJumping => "long_jumping",
        Pose.Sliding => "sliding",
        Pose.Shooting => "shooting",
        Pose.Inhaling => "inhaling",
        _ => throw new ArgumentOutOfRangeException(nameof(pose))
    };

    public static Pose? TryByName(string name) => name switch
    {
        "standing" => Pose.Standing,
        "sleeping" => Pose.Sleeping,
        "fall_flying" => Pose.FallFlying,
        "swimming" => Pose.Swimming,
        "spin_attack" => Pose.SpinAttack,
        "crouching" => Pose.Crouching,
        "dying" => Pose.Dying,
        "sitting" => Pose.Sitting,
        "long_jumping" => Pose.LongJumping,
        "sliding" => Pose.Sliding,
        "shooting" => Pose.Shooting,
        "inhaling" => Pose.Inhaling,
        _ => null
    };

    //Vanilla numeric pose ids used by the metadata serializer, matching net.minecraft.world.entity.Pose ids
    public static int GetId(this Pose pose) => pose switch
    {
        Pose.Standing => 0,
        Pose.FallFlying => 1,
        Pose.Sleeping => 2,
        Pose.Swimming => 3,
        Pose.SpinAttack => 4,
        Pose.Crouching => 5,
        Pose.LongJumping => 6,
        Pose.Dying => 7,
        Pose.Sitting => 10,
        Pose.Sliding => 15,
        Pose.Shooting => 16,
        Pose.Inhaling => 17,
        _ => 0
    };

    public static Pose ById(int id) => id switch
    {
        1 => Pose.FallFlying,
        2 => Pose.Sleeping,
        3 => Pose.Swimming,
        4 => Pose.SpinAttack,
        5 => Pose.Crouching,
        6 => Pose.LongJumping,
        7 => Pose.Dying,
        10 => Pose.Sitting,
        15 => Pose.Sliding,
        16 => Pose.Shooting,
        17 => Pose.Inhaling,
        _ => Pose.Standing
    };

    public static readonly Codec<Pose> Codec = new StringEnumCodec<Pose>(
        (Pose.Standing, "standing"),
        (Pose.Sleeping, "sleeping"),
        (Pose.FallFlying, "fall_flying"),
        (Pose.Swimming, "swimming"),
        (Pose.SpinAttack, "spin_attack"),
        (Pose.Crouching, "crouching"),
        (Pose.Dying, "dying"),
        (Pose.Sitting, "sitting"),
        (Pose.LongJumping, "long_jumping"),
        (Pose.Sliding, "sliding"),
        (Pose.Shooting, "shooting"),
        (Pose.Inhaling, "inhaling"));

    public static readonly Codec<Pose> CODEC = Codec;
}
