using System.Numerics;
using NacreCraft.Client.Level;
using NacreCraft.Client.Render.Entity.State;
using NacreCraft.Client.Render.Rendertype;
using NacreCraft.Primitives;
using NacreCraft.Registry;

namespace NacreCraft.Client.Render.Entity;

//EntityShadowRenderer builds vanilla-style ground shadow quads around an entity, maps to ShadowFeatureRenderer
//Samples solid blocks under the entity and writes one alpha-blended quad per lit block face into EntityShadow RenderType
public static class EntityShadowRenderer
{
    private static readonly Identifier ShadowTexture = Identifier.WithDefaultNamespace("misc/shadow");

    public static void Render(EntityVertexBuilder builder, EntityRenderState state, float shadowRadius, float shadowStrength,
        Vector3 cameraPosition, ClientLevel level)
    {
        var radius = Math.Min(shadowRadius, 32f);
        if (radius <= 0f || shadowStrength <= 0f) return;
        var distanceSq = Vector3.DistanceSquared(cameraPosition, state.Position);
        var power = (1f - distanceSq / 256f) * shadowStrength;
        if (power <= 0f) return;

        var x0 = (int)MathF.Floor(state.Position.X - radius);
        var x1 = (int)MathF.Floor(state.Position.X + radius);
        var z0 = (int)MathF.Floor(state.Position.Z - radius);
        var z1 = (int)MathF.Floor(state.Position.Z + radius);
        var depth = Math.Min(power / 0.5f - 1f, radius);
        var y0 = (int)MathF.Floor(state.Position.Y - depth);
        var y1 = (int)MathF.Floor(state.Position.Y);
        builder.UseRenderType(RenderTypes.EntityShadow(ShadowTexture));

        for (var z = z0; z <= z1; z++)
        for (var x = x0; x <= x1; x++)
        for (var y = y0; y <= y1; y++)
        {
            var pos = new BlockPos(x, y, z);
            var below = new BlockPos(x, y - 1, z);
            var belowState = level.GetBlockState(below);
            if (belowState.IsAir) continue;
            var brightness = Math.Max(level.GetBlockLight(pos), level.GetSkyLight(pos));
            if (brightness <= 3) continue;
            //Only full solid faces receive a shadow; this covers normal terrain without needing the full VoxelShape API
            if (!belowState.Owner.SolidRender(belowState)) continue;

            var powerAtDepth = power - (state.Position.Y - y) * 0.5f;
            var alpha = Math.Clamp(powerAtDepth * 0.5f * (brightness / 15f), 0f, 1f);
            if (alpha <= 0f) continue;

            var x01 = x - state.Position.X;
            var x11 = x + 1f - state.Position.X;
            var z01 = z - state.Position.Z;
            var z11 = z + 1f - state.Position.Z;
            var u0 = -x01 / (2f * radius) + 0.5f;
            var u1 = -x11 / (2f * radius) + 0.5f;
            var v0 = -z01 / (2f * radius) + 0.5f;
            var v1 = -z11 / (2f * radius) + 0.5f;
            var color = ((int)(alpha * 255f) << 24) | 0x00FFFFFF;
            var normal = Vector3.UnitY;

            builder.AddVertex(new Vector3(x, y, z), color, u0, v0, 0, 0xF000F0, normal);
            builder.AddVertex(new Vector3(x, y, z + 1f), color, u0, v1, 0, 0xF000F0, normal);
            builder.AddVertex(new Vector3(x + 1f, y, z + 1f), color, u1, v1, 0, 0xF000F0, normal);
            builder.AddVertex(new Vector3(x + 1f, y, z), color, u1, v0, 0, 0xF000F0, normal);
        }
    }
}
