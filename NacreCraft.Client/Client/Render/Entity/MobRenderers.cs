using NacreCraft.Client.Blaze3d.Vertex;
using NacreCraft.Client.Model;
using NacreCraft.Client.Render.Entity.State;
using NacreCraft.Client.Render.Rendertype;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Items.Equipment;
using NacreCraft.Registry;

namespace NacreCraft.Client.Render.Entity;

//HumanoidMobRenderer shared humanoid skin renderer, maps to vanilla HumanoidMobRenderer
//After the base model it renders equipped armor using the equipment asset layers and slot-specific armor models
public abstract class HumanoidMobRenderer : MobRenderer
{
    private static readonly EquipmentSlot[] ArmorSlots =
        { EquipmentSlot.CHEST, EquipmentSlot.LEGS, EquipmentSlot.FEET, EquipmentSlot.HEAD };
    private readonly Dictionary<(EquipmentSlot Slot, bool Baby), HumanoidArmorModel> _armorModels = new();

    protected HumanoidMobRenderer(HumanoidModel model, float shadowRadius = 0.5f) : base(model, shadowRadius) { }

    public override void Render(PoseStack poseStack, EntityVertexBuilder builder, EntityRenderState state)
    {
        base.Render(poseStack, builder, state);
        var equipment = state.Equipment;
        if (equipment is null || equipment.Count == 0) return;
        foreach (var slot in ArmorSlots) RenderArmor(poseStack, builder, state, equipment, slot);
    }

    private void RenderArmor(PoseStack poseStack, EntityVertexBuilder builder, EntityRenderState state,
        IReadOnlyDictionary<EquipmentSlot, ItemStack> equipment, EquipmentSlot slot)
    {
        if (!equipment.TryGetValue(slot, out var stack) || stack.IsEmpty()) return;
        if (stack.Get(DataComponents.EQUIPPABLE) is not Equippable equippable) return;
        if (!equippable.AssetId.IsPresent || equippable.Slot != slot) return;
        var assetId = equippable.AssetId.Get().Identifier;
        var baby = state.IsBaby;
        var layerType = baby ? "humanoid_baby" : slot == EquipmentSlot.LEGS ? "humanoid_leggings" : "humanoid";
        var layers = EquipmentAssets.GetLayers(assetId, layerType);
        if (layers.Count == 0) return;
        var model = GetArmorModel(slot, baby);
        var dye = stack.Get(DataComponents.DYED_COLOR) as DyedItemColor;
        foreach (var layer in layers)
        {
            var color = layer.Dyeable ? dye?.Rgb ?? layer.ColorWhenUndyed : -1;
            if ((color & unchecked((int)0xFF000000)) == 0) continue;
            builder.UseRenderType(RenderTypes.ArmorCutoutNoCull(layer.Texture));
            poseStack.PushPose();
            RenderModel(poseStack, builder, state, model, color);
            poseStack.PopPose();
        }
    }

    private HumanoidArmorModel GetArmorModel(EquipmentSlot slot, bool baby)
    {
        if (!_armorModels.TryGetValue((slot, baby), out var model))
        {
            model = HumanoidArmorModel.Create(slot, baby);
            _armorModels[(slot, baby)] = model;
        }
        return model;
    }
}

//PlayerRenderer player skin renderer, maps to vanilla PlayerRenderer
//Uses the default wide Steve skin; custom profile skins arrive with the skin manager
public sealed class PlayerRenderer : HumanoidMobRenderer
{
    public PlayerRenderer() : base(new PlayerModel()) { }

    public override Identifier Texture => EntityTexture("player/wide/steve.png");
}

//ZombieRenderer zombie-family renderer, maps to vanilla ZombieRenderer/HuskRenderer/DrownedRenderer
//Texture, baby texture and model scale vary by variant (husk 1.0625, drowned/villager/piglin use their own skins)
public sealed class ZombieRenderer : HumanoidMobRenderer
{
    private readonly Identifier _texture;
    private readonly Identifier _babyTexture;
    private readonly float _modelScale;
    private readonly HumanoidModel _babyModel;
    private readonly Identifier? _outerTexture;
    private readonly Identifier? _babyOuterTexture;
    private readonly DrownedModel _outerModel = new(0.25f);
    private readonly BabyZombieModel _babyOuterModel = new(0.25f);

    public ZombieRenderer(string texture = "zombie/zombie.png", string babyTexture = "zombie/zombie_baby.png",
        float modelScale = 1f, HumanoidModel? model = null, HumanoidModel? babyModel = null,
        string? outerTexture = null, string? babyOuterTexture = null)
        : base(model ?? new HumanoidModel())
    {
        _texture = EntityTexture(texture);
        _babyTexture = EntityTexture(babyTexture);
        _modelScale = modelScale;
        _babyModel = babyModel ?? new BabyZombieModel();
        _outerTexture = outerTexture is null ? null : EntityTexture(outerTexture);
        _babyOuterTexture = babyOuterTexture is null ? null : EntityTexture(babyOuterTexture);
    }

    public override Identifier Texture => _texture;

    protected override float ModelScale => _modelScale;

    protected override bool HasBabyModel => true;

    protected override EntityModel GetModel(EntityRenderState state)
        => state.IsBaby ? _babyModel : Model;

    public override RenderType RenderType(EntityRenderState state)
        => RenderTypes.EntityCutout(state.IsBaby ? _babyTexture : _texture);

    public override void Render(PoseStack poseStack, EntityVertexBuilder builder, EntityRenderState state)
    {
        base.Render(poseStack, builder, state);
        if (_outerTexture is null) return;
        var outerTexture = state.IsBaby ? _babyOuterTexture : _outerTexture;
        if (outerTexture is null) return;
        builder.UseRenderType(RenderTypes.EntityCutout(outerTexture.Value));
        poseStack.PushPose();
        RenderModel(poseStack, builder, state, state.IsBaby ? _babyOuterModel : _outerModel);
        poseStack.PopPose();
    }
}

//SkeletonRenderer skeleton-family renderer, maps to vanilla SkeletonRenderer/StrayRenderer/WitherSkeletonRenderer
public sealed class SkeletonRenderer : HumanoidMobRenderer
{
    private readonly Identifier _texture;
    private readonly float _modelScale;
    private readonly Identifier? _outerTexture;
    private readonly SkeletonModel? _outerModel;

    public SkeletonRenderer(string texture = "skeleton/skeleton.png", float modelScale = 1f,
        string? outerTexture = null, float outerGrow = 0.25f, HumanoidModel? model = null)
        : base(model ?? new SkeletonModel())
    {
        _texture = EntityTexture(texture);
        _modelScale = modelScale;
        _outerTexture = outerTexture is null ? null : EntityTexture(outerTexture);
        if (_outerTexture is not null)
            _outerModel = new SkeletonModel(HumanoidOuterModel.CreateRoot(false, 64f, 32f, outerGrow));
    }

    public override Identifier Texture => _texture;

    protected override float ModelScale => _modelScale;

    public override void Render(PoseStack poseStack, EntityVertexBuilder builder, EntityRenderState state)
    {
        base.Render(poseStack, builder, state);
        if (_outerTexture is null || _outerModel is null) return;
        builder.UseRenderType(RenderTypes.EntityCutout(_outerTexture.Value));
        poseStack.PushPose();
        RenderModel(poseStack, builder, state, _outerModel);
        poseStack.PopPose();
    }
}

//CowRenderer cow renderer, maps to vanilla CowRenderer/MooshroomRenderer
public sealed class CowRenderer : MobRenderer
{
    private readonly Identifier _texture;
    private readonly Identifier _babyTexture;
    private readonly BabyCowModel _babyModel = new();
    private readonly ColdCowModel _coldModel = new();
    private readonly WarmCowModel _warmModel = new();

    public CowRenderer(string texture = "cow/cow_temperate.png", string babyTexture = "cow/cow_temperate_baby.png")
        : base(new CowModel(), 0.7f)
    {
        _texture = EntityTexture(texture);
        _babyTexture = EntityTexture(babyTexture);
    }

    public override Identifier Texture => _texture;

    protected override bool HasBabyModel => true;

    protected override EntityModel GetModel(EntityRenderState state)
        => state.IsBaby ? _babyModel
            : state.VariantModel == "cold" ? _coldModel
            : state.VariantModel == "warm" ? _warmModel
            : Model;

    public override RenderType RenderType(EntityRenderState state)
    {
        var variant = state.IsBaby ? state.BabyVariantTexture : state.VariantTexture;
        var texture = variant.HasValue ? EntityTexture(variant.Value) : state.IsBaby ? _babyTexture : _texture;
        return RenderTypes.EntityCutout(texture);
    }
}

//PigRenderer pig renderer, maps to vanilla PigRenderer
public sealed class PigRenderer : MobRenderer
{
    private static readonly Identifier NormalTexture = EntityTexture("pig/pig_temperate.png");
    private static readonly Identifier NormalBabyTexture = EntityTexture("pig/pig_temperate_baby.png");
    private readonly BabyPigModel _babyModel = new();
    private readonly ColdPigModel _coldModel = new();

    public PigRenderer() : base(new PigModel(), 0.7f) { }

    public override Identifier Texture => NormalTexture;

    protected override bool HasBabyModel => true;

    protected override EntityModel GetModel(EntityRenderState state)
        => state.IsBaby ? _babyModel : state.VariantModel == "cold" ? _coldModel : Model;

    public override RenderType RenderType(EntityRenderState state)
    {
        var variant = state.IsBaby ? state.BabyVariantTexture : state.VariantTexture;
        var texture = variant.HasValue ? EntityTexture(variant.Value)
            : state.IsBaby ? NormalBabyTexture : NormalTexture;
        return RenderTypes.EntityCutout(texture);
    }
}

//SheepRenderer sheep renderer, maps to vanilla SheepRenderer
//Renders the base skin, then the inflated wool model in its own cutout batch when the sheep is not sheared
public sealed class SheepRenderer : MobRenderer
{
    private static readonly Identifier WoolTexture = EntityTexture("sheep/sheep_wool.png");
    private static readonly Identifier UndercoatTexture = EntityTexture("sheep/sheep_wool_undercoat.png");
    private static readonly Identifier BabyTexture = EntityTexture("sheep/sheep_baby.png");
    private static readonly Identifier BabyWoolTexture = EntityTexture("sheep/sheep_wool_baby.png");
    private readonly SheepWoolModel _woolModel = new();
    private readonly BabySheepModel _babyModel = new();
    private readonly BabySheepModel _babyWoolModel = new();

    public SheepRenderer() : base(new SheepModel(), 0.7f) { }

    public override Identifier Texture => EntityTexture("sheep/sheep.png");

    protected override bool HasBabyModel => true;

    protected override EntityModel GetModel(EntityRenderState state) => state.IsBaby ? _babyModel : Model;

    public override RenderType RenderType(EntityRenderState state)
        => RenderTypes.EntityCutout(state.IsBaby ? BabyTexture : Texture);

    public override void Render(PoseStack poseStack, EntityVertexBuilder builder, EntityRenderState state)
    {
        base.Render(poseStack, builder, state);
        //Vanilla undercoat layer renders for colored (non-white) adult sheep; white is opaque ARGB 0xFFFFFFFF = -1
        if (!state.IsBaby && state.WoolColor != -1)
        {
            builder.UseRenderType(RenderTypes.EntityCutout(UndercoatTexture));
            poseStack.PushPose();
            RenderModel(poseStack, builder, state, Model, state.WoolColor);
            poseStack.PopPose();
        }
        if (state.IsSheared) return;
        builder.UseRenderType(RenderTypes.EntityCutout(state.IsBaby ? BabyWoolTexture : WoolTexture));
        poseStack.PushPose();
        RenderModel(poseStack, builder, state, state.IsBaby ? _babyWoolModel : _woolModel, state.WoolColor);
        poseStack.PopPose();
    }
}

//ChickenRenderer chicken renderer, maps to vanilla ChickenRenderer
public sealed class ChickenRenderer : MobRenderer
{
    private static readonly Identifier NormalTexture = EntityTexture("chicken/chicken_temperate.png");
    private static readonly Identifier NormalBabyTexture = EntityTexture("chicken/chicken_temperate_baby.png");
    private readonly BabyChickenModel _babyModel = new();
    private readonly ColdChickenModel _coldModel = new();

    public ChickenRenderer() : base(new ChickenModel(), 0.3f) { }

    public override Identifier Texture => NormalTexture;

    protected override bool HasBabyModel => true;

    protected override EntityModel GetModel(EntityRenderState state)
        => state.IsBaby ? _babyModel : state.VariantModel == "cold" ? _coldModel : Model;

    public override RenderType RenderType(EntityRenderState state)
    {
        var variant = state.IsBaby ? state.BabyVariantTexture : state.VariantTexture;
        var texture = variant.HasValue ? EntityTexture(variant.Value)
            : state.IsBaby ? NormalBabyTexture : NormalTexture;
        return RenderTypes.EntityCutout(texture);
    }
}

//CreeperRenderer creeper renderer, maps to vanilla CreeperRenderer
public sealed class CreeperRenderer : MobRenderer
{
    public CreeperRenderer() : base(new CreeperModel(), 0.5f) { }

    public override Identifier Texture => EntityTexture("creeper/creeper.png");
}

//SquidRenderer squid/glow squid renderer, maps to vanilla SquidRenderer/GlowSquidRenderer
public sealed class SquidRenderer : MobRenderer
{
    private readonly Identifier _texture;
    private readonly Identifier _babyTexture;
    private readonly BabySquidModel _babyModel = new();

    public SquidRenderer(string texture = "squid/squid.png", string babyTexture = "squid/squid_baby.png")
        : base(new SquidModel(), 0.7f)
    {
        _texture = EntityTexture(texture);
        _babyTexture = EntityTexture(babyTexture);
    }

    public override Identifier Texture => _texture;

    protected override bool HasBabyModel => true;

    protected override EntityModel GetModel(EntityRenderState state) => state.IsBaby ? _babyModel : Model;

    public override RenderType RenderType(EntityRenderState state)
        => RenderTypes.EntityCutout(state.IsBaby ? _babyTexture : _texture);

    protected override System.Numerics.Matrix4x4 BuildLivingTransform(EntityRenderState state)
    {
        //Vanilla SquidRenderer overrides setupRotations with its own translate/rotate/translate chain
        var living = new PoseStack();
        living.Translate(0f, -1.501f, 0f);
        living.Scale(-1f, -1f, 1f);
        living.Translate(0f, state.IsBaby ? -0.6f : -1.2f, 0f);
        var xBodyRot = state.XRot * (MathF.PI / 180f);
        if (xBodyRot != 0f)
            living.Rotate(System.Numerics.Quaternion.CreateFromAxisAngle(System.Numerics.Vector3.UnitX, xBodyRot));
        living.Rotate(System.Numerics.Quaternion.CreateFromAxisAngle(System.Numerics.Vector3.UnitY,
            (180f - state.YBodyRot) * (MathF.PI / 180f)));
        living.Translate(0f, state.IsBaby ? 0.25f : 0.5f, 0f);
        return living.Copy();
    }
}

//PolarBearRenderer polar bear renderer, maps to vanilla PolarBearRenderer
public sealed class PolarBearRenderer : MobRenderer
{
    private readonly BabyPolarBearModel _babyModel = new();

    public PolarBearRenderer() : base(new PolarBearModel(), 0.9f) { }

    public override Identifier Texture => EntityTexture("bear/polarbear.png");

    protected override bool HasBabyModel => true;

    protected override EntityModel GetModel(EntityRenderState state) => state.IsBaby ? _babyModel : Model;

    protected override float GetModelScale(EntityRenderState state) => state.IsBaby ? 1f : 1.2f;

    public override RenderType RenderType(EntityRenderState state)
        => RenderTypes.EntityCutout(EntityTexture(state.IsBaby ? "bear/polarbear_baby.png" : "bear/polarbear.png"));
}

//EndermiteRenderer endermite renderer, maps to vanilla EndermiteRenderer
public sealed class EndermiteRenderer : MobRenderer
{
    public EndermiteRenderer() : base(new EndermiteModel(), 0.3f) { }

    public override Identifier Texture => EntityTexture("endermite/endermite.png");
}

//SilverfishRenderer silverfish renderer, maps to vanilla SilverfishRenderer
public sealed class SilverfishRenderer : MobRenderer
{
    public SilverfishRenderer() : base(new SilverfishModel(), 0.3f) { }

    public override Identifier Texture => EntityTexture("silverfish/silverfish.png");
}

//ArmorStandRenderer armor stand renderer, maps to vanilla ArmorStandRenderer
//Pose and showArms/showBasePlate flags are not synced yet; renders the default standing pose
public sealed class ArmorStandRenderer : MobRenderer
{
    public ArmorStandRenderer() : base(new ArmorStandModel(), 0f) { }

    public override Identifier Texture => EntityTexture("armorstand/armorstand.png");
}

//ArrowRenderer arrow/spectral arrow renderer, maps to vanilla ArrowRenderer/SpectralArrowRenderer
public sealed class ArrowRenderer : EntityRenderer
{
    private readonly Identifier _texture;

    public ArrowRenderer(string texture)
    {
        _texture = Identifier.WithDefaultNamespace("entity/projectiles/" + texture);
    }

    public override EntityModel Model { get; } = new ArrowModel();

    public override Identifier Texture => _texture;

    public override RenderType RenderType(EntityRenderState state) => RenderTypes.EntityCutoutCull(_texture);

    public override void Render(PoseStack poseStack, EntityVertexBuilder builder, EntityRenderState state)
    {
        poseStack.PushPose();
        //Vanilla ArrowRenderer: rotateY(yRot - 90), rotateZ(xRot); YBodyRot carries absolute yaw for non-living entities
        poseStack.Rotate(System.Numerics.Quaternion.CreateFromAxisAngle(System.Numerics.Vector3.UnitZ,
            state.XRot * (MathF.PI / 180f)));
        poseStack.Rotate(System.Numerics.Quaternion.CreateFromAxisAngle(System.Numerics.Vector3.UnitY,
            (state.YBodyRot - 90f) * (MathF.PI / 180f)));
        Model.SetupAnim(state);
        Model.RenderToBuffer(poseStack, builder, state.LightCoords, 0, -1, state.Position);
        poseStack.PopPose();
    }
}

//SlimeRenderer slime renderer, maps to vanilla SlimeRenderer
//Size/squish metadata is not synced in the current Game layer; renders the default size-1 cube with outer translucent layer
public sealed class SlimeRenderer : MobRenderer
{
    private static readonly Identifier SlimeTexture = EntityTexture("slime/slime.png");
    private readonly SlimeOuterModel _outerModel = new();

    public SlimeRenderer() : base(new SlimeModel(), 0.25f) { }

    public override Identifier Texture => SlimeTexture;

    protected override bool HasBabyModel => true;

    public override void Render(PoseStack poseStack, EntityVertexBuilder builder, EntityRenderState state)
    {
        base.Render(poseStack, builder, state);
        builder.UseRenderType(RenderTypes.EntityTranslucent(SlimeTexture));
        poseStack.PushPose();
        RenderModel(poseStack, builder, state, _outerModel);
        poseStack.PopPose();
    }
}

//VillagerRenderer villager renderer, maps to vanilla VillagerRenderer
//Profession/type overlays and crossed-arms item layer wait on villager metadata and item models
public sealed class VillagerRenderer : MobRenderer
{
    private static readonly Identifier AdultTexture = EntityTexture("villager/villager.png");
    private static readonly Identifier BabyTexture = EntityTexture("villager/villager_baby.png");
    private readonly BabyVillagerModel _babyModel = new();

    public VillagerRenderer() : base(new VillagerModel(), 0.5f) { }

    public override Identifier Texture => AdultTexture;

    protected override bool HasBabyModel => true;

    protected override EntityModel GetModel(EntityRenderState state) => state.IsBaby ? _babyModel : Model;

    public override RenderType RenderType(EntityRenderState state)
        => RenderTypes.EntityCutout(state.IsBaby ? BabyTexture : AdultTexture);
}

//LeashKnotRenderer leash fence knot renderer, maps to vanilla LeashKnotRenderer
//Renders without living transforms, flipping axes around the knot position like vanilla submit
public sealed class LeashKnotRenderer : EntityRenderer
{
    public override EntityModel Model { get; } = new LeashKnotModel();

    public override Identifier Texture => Identifier.WithDefaultNamespace("entity/lead_knot/lead_knot");

    public override void Render(PoseStack poseStack, EntityVertexBuilder builder, EntityRenderState state)
    {
        poseStack.PushPose();
        poseStack.Scale(-1f, -1f, 1f);
        Model.SetupAnim(state);
        Model.RenderToBuffer(poseStack, builder, state.LightCoords, 0, -1, state.Position);
        poseStack.PopPose();
    }
}

//SpiderRenderer spider renderer, maps to vanilla SpiderRenderer/CaveSpiderRenderer
public sealed class SpiderRenderer : MobRenderer
{
    private readonly Identifier _texture;
    private readonly float _modelScale;

    public SpiderRenderer(string texture = "spider/spider.png", float modelScale = 1f, float shadowRadius = 0.8f)
        : base(new SpiderModel(), shadowRadius)
    {
        _texture = EntityTexture(texture);
        _modelScale = modelScale;
    }

    public override Identifier Texture => _texture;

    protected override float ModelScale => _modelScale;
}
