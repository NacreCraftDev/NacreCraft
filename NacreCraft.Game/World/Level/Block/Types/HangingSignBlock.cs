using NacreCraft.Registry.State;

namespace NacreCraft.Game.World.Level.Block;

//HangingSignBlock behavior contract for ceiling and wall hanging signs, maps to vanilla net.minecraft.world.level.block.HangingSignBlock
//Reports the attachment point used to decide whether another hanging sign can be chained above or beside it
public interface HangingSignBlock
{
    //AttachmentPoint whether this hanging sign hangs from a ceiling, ceiling middle or a wall, maps to vanilla attachmentPoint
    Attachment AttachmentPoint(BlockState state);

    //GetAttachmentPoint resolves the attachment of a state, ceiling for non-hanging-sign blocks, maps to vanilla getAttachmentPoint
    static Attachment GetAttachmentPoint(BlockState blockState)
        => blockState.Owner is HangingSignBlock hangingSign
            ? hangingSign.AttachmentPoint(blockState)
            : Attachment.ceiling;

    //Attachment hanging attachment kind, maps to vanilla HangingSignBlock.Attachment
    enum Attachment
    {
        wall,
        ceiling,
        ceiling_middle,
    }
}

//HangingSignAttachmentExtensions serialization helpers for HangingSignBlock.Attachment, maps to StringRepresentable.getSerializedName
public static class HangingSignAttachmentExtensions
{
    public static string GetSerializedName(this HangingSignBlock.Attachment attachment) => attachment switch
    {
        HangingSignBlock.Attachment.wall => "wall",
        HangingSignBlock.Attachment.ceiling_middle => "ceiling_middle",
        _ => "ceiling",
    };
}
