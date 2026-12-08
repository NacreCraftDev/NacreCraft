using NacreCraft.Client.Render.Model.Sprite;

namespace NacreCraft.Client.Render.Model.Geometry;

//UnbakedGeometry model geometry that resolves texture slots and bakes quads, maps to vanilla
//net.minecraft.client.resources.model.geometry.UnbakedGeometry
public interface UnbakedGeometry
{
    public static readonly UnbakedGeometry Empty = new EmptyGeometry();

    QuadCollection Bake(TextureSlots textureSlots, ModelBaker modelBaker, ModelState modelState, ModelDebugName debugName);

    private sealed class EmptyGeometry : UnbakedGeometry
    {
        public QuadCollection Bake(TextureSlots textureSlots, ModelBaker modelBaker, ModelState modelState, ModelDebugName debugName)
            => QuadCollection.Empty;
    }
}
