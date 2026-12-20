using NacreCraft.Client.Color.Block;
using NacreCraft.Client.Render.Model;
using NacreCraft.Client.Render.Model.Sprite;
using NacreCraft.Client.Render.World;
using NacreCraft.Game.World.Level.Material;
using NacreCraft.Registry;
using NacreCraft.Registry.State;

namespace NacreCraft.Client.Render.Block;

//FluidStateModelSet the water/lava/fallback model lookup, maps to
//net.minecraft.client.renderer.block.FluidStateModelSet
public sealed class FluidStateModelSet
{
    private static readonly FluidModel.Unbaked WaterModel = new(
        new Material(Identifier.WithDefaultNamespace("block/water_still")),
        new Material(Identifier.WithDefaultNamespace("block/water_flow")),
        new Material(Identifier.WithDefaultNamespace("block/water_overlay")),
        BlockTintSources.Water());

    private static readonly FluidModel.Unbaked LavaModel = new(
        new Material(Identifier.WithDefaultNamespace("block/lava_still")),
        new Material(Identifier.WithDefaultNamespace("block/lava_flow")),
        null,
        null);

    private readonly Dictionary<Fluid, FluidModel> _modelByFluid;
    private readonly FluidModel _missingModel;

    public FluidStateModelSet(IReadOnlyDictionary<Fluid, FluidModel> modelByFluid, FluidModel missingModel)
    {
        _modelByFluid = new Dictionary<Fluid, FluidModel>(modelByFluid);
        _missingModel = missingModel;
    }

    public static Dictionary<Fluid, FluidModel> Bake(MaterialBaker materials)
    {
        var name = new FluidModelName();
        var water = WaterModel.Bake(materials, name);
        var lava = LavaModel.Bake(materials, name);
        return new Dictionary<Fluid, FluidModel>
        {
            [Fluids.Water] = water,
            [Fluids.FlowingWater] = water,
            [Fluids.Lava] = lava,
            [Fluids.FlowingLava] = lava
        };
    }

    //Create builds the live set plus a missing fallback from the shared material baker
    public static FluidStateModelSet Create(MaterialBaker materials)
    {
        var models = Bake(materials);
        var name = new FluidModelName();
        var missing = materials.Get(new Material(Identifier.WithDefaultNamespace("missingno")), name);
        var missingModel = new FluidModel(ChunkSectionLayer.Solid, missing, missing, null, null);
        return new FluidStateModelSet(models, missingModel);
    }

    public FluidModel Get(FluidState state)
        => _modelByFluid.TryGetValue(state.Type, out var model) ? model : _missingModel;

    private sealed class FluidModelName : ModelDebugName
    {
        public string DebugName() => "fluid";
    }
}
