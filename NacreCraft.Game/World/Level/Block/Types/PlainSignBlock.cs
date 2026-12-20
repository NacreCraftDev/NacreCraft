using NacreCraft.Registry.State;

namespace NacreCraft.Game.World.Level.Block;

//PlainSignBlock behavior contract for ordinary standing and wall signs, maps to vanilla net.minecraft.world.level.block.PlainSignBlock
//Reports whether the sign is attached to the ground or a wall
public interface PlainSignBlock
{
    //AttachmentPoint whether this sign state stands on the ground or hangs on a wall, maps to vanilla attachmentPoint
    Attachment AttachmentPoint(BlockState state);

    //GetAttachmentPoint resolves the attachment of a state, ground for non-plain-sign blocks, maps to vanilla getAttachmentPoint
    static Attachment GetAttachmentPoint(BlockState blockState)
        => blockState.Owner is PlainSignBlock plainSign
            ? plainSign.AttachmentPoint(blockState)
            : Attachment.ground;

    //Attachment ground or wall attachment kind, maps to vanilla PlainSignBlock.Attachment
    enum Attachment
    {
        wall,
        ground,
    }
}

//PlainSignAttachmentExtensions serialization helpers for PlainSignBlock.Attachment, maps to StringRepresentable.getSerializedName
public static class PlainSignAttachmentExtensions
{
    public static string GetSerializedName(this PlainSignBlock.Attachment attachment)
        => attachment == PlainSignBlock.Attachment.wall ? "wall" : "ground";
}
