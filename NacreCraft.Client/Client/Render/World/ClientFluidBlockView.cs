using NacreCraft.Client.Level;
using NacreCraft.Client.Render.Block;
using NacreCraft.Primitives;
using NacreCraft.Registry.State;

namespace NacreCraft.Client.Render.World;

//ClientFluidBlockView adapts ClientLevel to the FluidRenderer read surface
//Light comes from the client light storage; tint is the fixed water color because biome color accessors are not wired yet
public sealed class ClientFluidBlockView : FluidBlockView
{
    private const int DefaultWaterTint = 4159204;

    private readonly ClientLevel _level;

    public ClientFluidBlockView(ClientLevel level) => _level = level;

    public BlockState GetBlockState(int x, int y, int z) => _level.GetBlockState(new BlockPos(x, y, z));

    public int GetBlockLight(BlockPos pos) => _level.GetBlockLight(pos);

    public int GetSkyLight(BlockPos pos) => _level.GetSkyLight(pos);

    public int GetBlockTint(BlockPos pos) => DefaultWaterTint;
}
