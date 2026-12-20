using System.Numerics;
using NacreCraft.Client.Model.Geom;
using NacreCraft.Client.Render.Entity.State;
using NacreCraft.Game.World.Entity;

namespace NacreCraft.Client.Model;

//HumanoidArmorModel armor layer model, maps to vanilla HumanoidArmorLayer armor mesh sets
//Each slot keeps only the covered humanoid parts; adult meshes use the 64x32 armor layout, baby meshes use 64x64
public sealed class HumanoidArmorModel : EntityModel
{
    private const float DegreesToRadians = MathF.PI / 180f;

    private readonly ModelPart? _head;
    private readonly ModelPart? _rightArm;
    private readonly ModelPart? _leftArm;
    private readonly ModelPart? _rightLeg;
    private readonly ModelPart? _leftLeg;

    private HumanoidArmorModel(ModelPart root) : base(root)
    {
        _head = root.HasChild("head") ? root.GetChild("head") : null;
        _rightArm = root.HasChild("right_arm") ? root.GetChild("right_arm") : null;
        _leftArm = root.HasChild("left_arm") ? root.GetChild("left_arm") : null;
        _rightLeg = root.HasChild("right_leg") ? root.GetChild("right_leg") : null;
        _leftLeg = root.HasChild("left_leg") ? root.GetChild("left_leg") : null;
    }

    public static HumanoidArmorModel Create(EquipmentSlot slot, bool baby)
        => new(baby ? CreateBabyRoot(slot) : CreateAdultRoot(slot));

    public override void SetupAnim(EntityRenderState state)
    {
        if (_head is not null)
        {
            _head.YRot = state.YRot * DegreesToRadians;
            _head.XRot = state.XRot * DegreesToRadians;
        }
        var swing = state.WalkAnimationPos;
        var amount = state.WalkAnimationSpeed;
        if (_rightArm is not null) _rightArm.XRot = MathF.Cos(swing * 0.6662f) * 2f * amount * 0.5f;
        if (_leftArm is not null) _leftArm.XRot = MathF.Cos(swing * 0.6662f + MathF.PI) * 2f * amount * 0.5f;
        if (_rightLeg is not null)
        {
            _rightLeg.XRot = MathF.Cos(swing * 0.6662f + MathF.PI) * 1.4f * amount;
            _rightLeg.YRot = 0.005f;
            _rightLeg.ZRot = 0.005f;
        }
        if (_leftLeg is not null)
        {
            _leftLeg.XRot = MathF.Cos(swing * 0.6662f) * 1.4f * amount;
            _leftLeg.YRot = -0.005f;
            _leftLeg.ZRot = -0.005f;
        }
    }

    private static ModelPart CreateAdultRoot(EquipmentSlot slot)
    {
        const float outer = 1.0f;
        const float inner = 0.5f;
        var root = new ModelPart(PartPose.Zero, new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>());
        switch (slot)
        {
            case EquipmentSlot.HEAD:
            {
                var hat = new ModelPartBuilder(64f, 32f).TexOffs(32, 0).Grow(outer + 0.5f)
                    .AddBox(-4f, -8f, -4f, 8f, 8f, 8f)
                    .Build(PartPose.Zero, 64f, 32f);
                var head = new ModelPartBuilder(64f, 32f).TexOffs(0, 0).Grow(outer)
                    .AddBox(-4f, -8f, -4f, 8f, 8f, 8f)
                    .Build(PartPose.Zero, 64f, 32f)
                    .AddChild("hat", hat);
                root.AddChild("head", head);
                break;
            }
            case EquipmentSlot.CHEST:
                root.AddChild("body", new ModelPartBuilder(64f, 32f).TexOffs(16, 16).Grow(outer)
                    .AddBox(-4f, 0f, -2f, 8f, 12f, 4f).Build(PartPose.Zero, 64f, 32f));
                root.AddChild("right_arm", new ModelPartBuilder(64f, 32f).TexOffs(40, 16).Grow(outer)
                    .AddBox(-3f, -2f, -2f, 4f, 12f, 4f).Build(PartPose.Offset(-5f, 2f, 0f), 64f, 32f));
                root.AddChild("left_arm", new ModelPartBuilder(64f, 32f).TexOffs(40, 16).Grow(outer).Mirror()
                    .AddBox(-1f, -2f, -2f, 4f, 12f, 4f).Build(PartPose.Offset(5f, 2f, 0f), 64f, 32f));
                break;
            case EquipmentSlot.LEGS:
                root.AddChild("body", new ModelPartBuilder(64f, 32f).TexOffs(16, 16).Grow(inner)
                    .AddBox(-4f, 0f, -2f, 8f, 12f, 4f).Build(PartPose.Zero, 64f, 32f));
                root.AddChild("right_leg", new ModelPartBuilder(64f, 32f).TexOffs(0, 16).Grow(inner - 0.1f)
                    .AddBox(-2f, 0f, -2f, 4f, 12f, 4f).Build(PartPose.Offset(-1.9f, 12f, 0f), 64f, 32f));
                root.AddChild("left_leg", new ModelPartBuilder(64f, 32f).TexOffs(0, 16).Grow(inner - 0.1f).Mirror()
                    .AddBox(-2f, 0f, -2f, 4f, 12f, 4f).Build(PartPose.Offset(1.9f, 12f, 0f), 64f, 32f));
                break;
            case EquipmentSlot.FEET:
                root.AddChild("right_leg", new ModelPartBuilder(64f, 32f).TexOffs(0, 16).Grow(outer - 0.1f)
                    .AddBox(-2f, 0f, -2f, 4f, 12f, 4f).Build(PartPose.Offset(-1.9f, 12f, 0f), 64f, 32f));
                root.AddChild("left_leg", new ModelPartBuilder(64f, 32f).TexOffs(0, 16).Grow(outer - 0.1f).Mirror()
                    .AddBox(-2f, 0f, -2f, 4f, 12f, 4f).Build(PartPose.Offset(1.9f, 12f, 0f), 64f, 32f));
                break;
        }
        return root;
    }

    private static ModelPart CreateBabyRoot(EquipmentSlot slot)
    {
        //BABY_OUTER_ARMOR_DEFORMATION = (-0.1, 0.5, 0.3), BABY_INNER_ARMOR_DEFORMATION = (-0.1, 0.3, 0.3)
        const float ox = -0.1f, oy = 0.5f, oz = 0.3f;
        const float ix = -0.1f, iy = 0.3f, iz = 0.3f;
        var root = new ModelPart(PartPose.Zero, new List<ModelPart.Cube>(), new Dictionary<string, ModelPart>());
        switch (slot)
        {
            case EquipmentSlot.HEAD:
                root.AddChild("head", new ModelPartBuilder(64f, 64f).TexOffs(0, 0).Grow(ox, oy, oz)
                    .AddBox(-4.5f, -7f, -4.5f, 9f, 8f, 8f).Build(PartPose.Offset(0f, 15f, 0f), 64f, 64f));
                break;
            case EquipmentSlot.CHEST:
                root.AddChild("body", new ModelPartBuilder(64f, 64f).TexOffs(0, 17).Grow(ox, oy, oz)
                    .AddBox(-3f, -3f, -1.5f, 6f, 5f, 3f).Build(PartPose.Offset(0f, 18f, 0f), 64f, 64f));
                root.AddChild("right_arm", new ModelPartBuilder(64f, 64f).TexOffs(30, 25).Grow(ox, oy, oz)
                    .AddBox(-1f, 0f, -1.53f, 2f, 5f, 3f).Build(PartPose.Offset(-3.5f, 15.5f, 0f), 64f, 64f));
                root.AddChild("left_arm", new ModelPartBuilder(64f, 64f).TexOffs(30, 17).Grow(ox, oy, oz)
                    .AddBox(-1f, 0f, -1.53f, 2f, 5f, 3f).Build(PartPose.Offset(3.5f, 15.5f, 0f), 64f, 64f));
                break;
            case EquipmentSlot.LEGS:
                root.AddChild("body", new ModelPartBuilder(64f, 64f).TexOffs(0, 17).Grow(ix, iy, iz)
                    .AddBox(-3f, -3f, -1.5f, 6f, 5f, 3f).Build(PartPose.Offset(0f, 18f, 0f), 64f, 64f));
                root.AddChild("waist", new ModelPartBuilder(64f, 64f).TexOffs(0, 36)
                    .Grow(ix - 0.1f, iy - 0.1f, iz - 0.1f)
                    .AddBox(-3f, -1.2f, -1.49f, 5.9f, 2f, 2.9f).Build(PartPose.Offset(0f, 19f, 0f), 64f, 64f));
                root.AddChild("left_leg", new ModelPartBuilder(64f, 64f).TexOffs(18, 24)
                    .Grow(ix - 0.1f, iy - 0.1f, iz - 0.1f)
                    .AddBox(-2f, -0.2f, -2f, 3f, 4f, 3f).Build(PartPose.Offset(1.5f, 20f, 0.5f), 64f, 64f));
                root.AddChild("right_leg", new ModelPartBuilder(64f, 64f).TexOffs(18, 17)
                    .Grow(ix - 0.1f, iy - 0.1f, iz - 0.1f)
                    .AddBox(-1f, -0.2f, -2f, 3f, 4f, 3f).Build(PartPose.Offset(-1.5f, 20f, 0.5f), 64f, 64f));
                break;
            case EquipmentSlot.FEET:
                root.AddChild("left_leg", new ModelPartBuilder(64f, 64f).TexOffs(0, 25).Grow(ox, oy, oz)
                    .AddBox(-2f, 2.9f, -2f, 3f, 1f, 3f).Build(PartPose.Offset(1.5f, 20f, 0.5f), 64f, 64f));
                root.AddChild("right_leg", new ModelPartBuilder(64f, 64f).TexOffs(0, 29).Grow(ox, oy, oz).Mirror()
                    .AddBox(-1f, 2.9f, -2f, 3f, 1f, 3f).Build(PartPose.Offset(-1.5f, 20f, 0.5f), 64f, 64f));
                break;
        }
        return root;
    }
}
