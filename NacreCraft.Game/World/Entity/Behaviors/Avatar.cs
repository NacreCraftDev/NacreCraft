using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Network.Protocol.Common;
using NacreCraft.Primitives;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Entity;

//Avatar the shared base of player-like entities, maps to vanilla net.minecraft.world.entity.Avatar
//Carries the profile, synced main arm and model customization byte, and the pose-dependent dimensions
public abstract class Avatar : LivingEntity
{
    public const int DEFAULT_MODEL_CUSTOMIZATION = 0;
    public const int DefaultModelCustomization = 0;
    public const float DEFAULT_EYE_HEIGHT = 1.62f;
    public const float DefaultEyeHeight = 1.62f;
    private const float CrouchBbHeight = 1.5f;
    public const float SwimmingBbWidth = 0.6f;
    public const float SwimmingBbHeight = 0.6f;
    public static readonly HumanoidArm DEFAULT_MAIN_HAND = HumanoidArm.Right;
    public static readonly HumanoidArm DefaultMainHand = HumanoidArm.Right;
    public static readonly Vec3 DefaultVehicleAttachment = new(0, 0.6, 0);

    //Synced entity data accessors for the main-hand arm and the visible model-part mask
    public static readonly EntityDataAccessor<HumanoidArm> DATA_PLAYER_MAIN_HAND =
        new(15, EntityDataSerializers.HumanoidArmId);

    public static readonly EntityDataAccessor<byte> DATA_PLAYER_MODE_CUSTOMISATION =
        new(16, EntityDataSerializers.Byte);

    public static readonly EntityDataAccessor<HumanoidArm> DataPlayerMainHand = DATA_PLAYER_MAIN_HAND;
    public static readonly EntityDataAccessor<byte> DataPlayerModeCustomisation = DATA_PLAYER_MODE_CUSTOMISATION;

    protected static readonly EntityDimensions StandingDimensions = EntityDimensions.Scalable(0.6f, 1.8f)
        .WithEyeHeight(DefaultEyeHeight)
        .WithAttachments(EntityAttachments.NewBuilder().Attach(EntityAttachment.VEHICLE, DefaultVehicleAttachment));

    protected static readonly IReadOnlyDictionary<Pose, EntityDimensions> Poses = new Dictionary<Pose, EntityDimensions>
    {
        [Pose.Standing] = StandingDimensions,
        [Pose.Sleeping] = EntityDimensions.Fixed(0.2f, 0.2f).WithEyeHeight(DefaultEyeHeight),
        [Pose.FallFlying] = EntityDimensions.Scalable(SwimmingBbWidth, SwimmingBbHeight).WithEyeHeight(0.4f),
        [Pose.Swimming] = EntityDimensions.Scalable(SwimmingBbWidth, SwimmingBbHeight).WithEyeHeight(0.4f),
        [Pose.SpinAttack] = EntityDimensions.Scalable(SwimmingBbWidth, SwimmingBbHeight).WithEyeHeight(0.4f),
        [Pose.Crouching] = EntityDimensions.Scalable(0.6f, CrouchBbHeight).WithEyeHeight(1.27f)
            .WithAttachments(EntityAttachments.NewBuilder().Attach(EntityAttachment.VEHICLE, DefaultVehicleAttachment)),
        [Pose.Dying] = EntityDimensions.Fixed(0.2f, 0.2f).WithEyeHeight(DefaultEyeHeight),
        [Pose.Sitting] = EntityDimensions.Scalable(0.6f, 1.8f).WithEyeHeight(DefaultEyeHeight),
    };

    protected Avatar()
    {
        SyncedData.Define(DATA_PLAYER_MAIN_HAND, DefaultMainHand);
        SyncedData.Define(DATA_PLAYER_MODE_CUSTOMISATION, (byte)DefaultModelCustomization);
    }

    public abstract ResolvableProfile GetProfile();

    public HumanoidArm GetMainArm() => SyncedData.Get(DATA_PLAYER_MAIN_HAND);

    public void SetMainArm(HumanoidArm mainArm) => SyncedData.Set(DATA_PLAYER_MAIN_HAND, mainArm);

    //IsModelPartShown whether the model part is enabled in the customization byte, maps to vanilla isModelPartShown
    public bool IsModelPartShown(PlayerModelPart part)
    {
        var customization = SyncedData.Get(DATA_PLAYER_MODE_CUSTOMISATION);
        return (customization & part.GetMask()) == part.GetMask();
    }

    public byte GetModelCustomization() => SyncedData.Get(DATA_PLAYER_MODE_CUSTOMISATION);

    public void SetModelCustomization(byte customization)
        => SyncedData.Set(DATA_PLAYER_MODE_CUSTOMISATION, customization);

    //GetDefaultDimensions the dimensions of a pose, maps to vanilla Avatar.getDefaultDimensions
    public override EntityDimensions GetDefaultDimensions(Pose pose)
        => Poses.TryGetValue(pose, out var dimensions) ? dimensions : StandingDimensions;
}
