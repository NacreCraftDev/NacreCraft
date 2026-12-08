namespace NacreCraft.Client.Render.Block.Model;

//BlockDisplayContext the context a block model updates in, maps to
//net.minecraft.client.renderer.block.model.BlockDisplayContext
//NC has no separate breaking/particle contexts yet, so one shared instance is enough
public sealed class BlockDisplayContext
{
    public static readonly BlockDisplayContext Instance = new();

    private BlockDisplayContext()
    {
    }
}
