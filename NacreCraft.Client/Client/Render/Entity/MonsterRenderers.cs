using System.Numerics;
using NacreCraft.Client.Blaze3d.Vertex;
using NacreCraft.Client.Model;
using NacreCraft.Client.Render.Entity.State;
using NacreCraft.Client.Render.Rendertype;
using NacreCraft.Primitives;
using NacreCraft.Registry;

namespace NacreCraft.Client.Render.Entity;

//Entity renderers for the monster family that lacked visual coverage; shared models keep the render batch pipeline exercised
//Skins follow vanilla entity texture paths, and guardian draws a client beam line when the synced attack target id resolves

public sealed class GhastRenderer : MobRenderer
{
    private static readonly Identifier Skin = EntityTexture("ghast/ghast.png");

    public GhastRenderer() : base(new SquidModel(), 1.5f) { }

    public override Identifier Texture => Skin;

    protected override float ModelScale => 4.0f;

    public override RenderType RenderType(EntityRenderState state) => RenderTypes.EntityCutout(Skin);
}

public sealed class GuardianRenderer : MobRenderer
{
    private readonly Identifier _skin;
    private readonly int _beamColor;
    private readonly float _modelScale;

    public GuardianRenderer(bool elder = false)
        : this(elder ? "guardian/elder_guardian.png" : "guardian/guardian.png",
            elder ? 1.9f : 0.95f, elder ? unchecked((int)0xFFFFD060) : unchecked((int)0xFF70E8FF))
    {
    }

    public GuardianRenderer(string skin, float scale, int beamColor) : base(new SquidModel(), 0.55f)
    {
        _skin = EntityTexture(skin);
        _modelScale = scale;
        _beamColor = beamColor;
    }

    public override Identifier Texture => _skin;

    protected override float ModelScale => _modelScale;

    public override RenderType RenderType(EntityRenderState state) => RenderTypes.EntityCutout(_skin);

    public override void Render(PoseStack poseStack, EntityVertexBuilder builder, EntityRenderState state)
    {
        base.Render(poseStack, builder, state);
        if (state.CustomData is not Vec3 target) return;
        var from = state.Position + new Vector3(0f, 0.5f, 0f);
        var to = new Vector3((float)target.X, (float)target.Y + 0.5f, (float)target.Z);
        builder.UseRenderType(RenderTypes.LinesTranslucent());
        builder.AddLine(from, to, _beamColor, 0.12f);
    }
}

public sealed class PhantomRenderer : MobRenderer
{
    private static readonly Identifier Skin = EntityTexture("phantom/phantom.png");

    public PhantomRenderer() : base(new PigModel(), 0.75f) { }

    public override Identifier Texture => Skin;

    protected override float ModelScale => 0.8f;
}

public sealed class RavagerRenderer : MobRenderer
{
    private static readonly Identifier Skin = EntityTexture("ravager/ravager.png");

    public RavagerRenderer() : base(new PolarBearModel(), 1.3f) { }

    public override Identifier Texture => Skin;

    protected override float ModelScale => 1.25f;
}

public sealed class StriderRenderer : MobRenderer
{
    private static readonly Identifier Skin = EntityTexture("strider/strider.png");

    public StriderRenderer() : base(new PigModel(), 0.7f) { }

    public override Identifier Texture => Skin;

    protected override float ModelScale => 1.4f;
}

public sealed class ZoglinRenderer : MobRenderer
{
    private static readonly Identifier Skin = EntityTexture("zoglin/zoglin.png");

    public ZoglinRenderer() : base(new PolarBearModel(), 1.0f) { }

    public override Identifier Texture => Skin;

    protected override float ModelScale => 1.1f;
}

public sealed class ShulkerRenderer : MobRenderer
{
    private static readonly Identifier Skin = EntityTexture("shulker/shulker.png");

    public ShulkerRenderer() : base(new SquidModel(), 0.8f) { }

    public override Identifier Texture => Skin;

    protected override float ModelScale => 0.9f;
}
