using NacreCraft.Game.World.Entity;
using NacreCraft.Primitives;

namespace NacreCraft.Game.World.Level.Block.Entity;

//SignBlockEntity the editable text of a sign, maps to the text surface of vanilla net.minecraft.world.level.block.entity.SignBlockEntity
//NC does not have a sign block entity type yet, so this stores the two faces without extending BlockEntity
public sealed class SignBlockEntity(BlockPos pos)
{
    public const int MaxTextLineWidth = 90;

    public BlockPos Pos { get; } = pos;

    public SignText FrontText { get; private set; } = new();

    public SignText BackText { get; private set; } = new();

    public SignText GetText(bool frontText) => frontText ? FrontText : BackText;

    public void SetText(SignText text, bool frontText)
    {
        if (frontText) FrontText = text;
        else BackText = text;
    }

    //UpdateText replaces one face through a callback, maps to vanilla updateText
    public void UpdateText(Func<SignText, SignText> updater, bool frontText)
        => SetText(updater(GetText(frontText)), frontText);

    //IsFacingFrontText whether the player edits the front face; NC has no sign rotation, so it is always the front
    public bool IsFacingFrontText(Player player) => true;
}
