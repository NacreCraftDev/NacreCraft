using System.Numerics;
using NacreCraft.Client.Render.Block;
using NacreCraft.Client.Render.Model.Geometry;
using NacreCraft.Client.Render.Model.Sprite;
using NacreCraft.Registry;

namespace NacreCraft.Client.Render.Model;

//ModelBaker the model lookup and material baking context handed to UnbakedGeometry.Bake, maps to vanilla
//net.minecraft.client.resources.model.ModelBaker
public interface ModelBaker
{
    ResolvedModel GetModel(Identifier location);

    BlockStateModelPart MissingBlockModelPart();

    MaterialBaker Materials();

    ModelBaker.Interner GetInterner();

    T Compute<T>(ModelBaker.SharedOperationKey<T> key);

    //Interner deduplicates equal vectors and material info shared by baked quads
    public interface Interner
    {
        Vector3 Vector(Vector3 vector);

        BakedQuad.MaterialInfo MaterialInfo(BakedQuad.MaterialInfo materialInfo);
    }

    //SharedOperationKey a computation memoized across all models of one bake
    public interface SharedOperationKey<T>
    {
        T Compute(ModelBaker baker);
    }
}
