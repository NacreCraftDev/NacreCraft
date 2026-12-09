using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Level.Block.Entity;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Items;

//SignApplicator an item that edits a sign, maps to vanilla net.minecraft.world.item.SignApplicator
public interface SignApplicator
{
    bool TryApplyToSign(ServerLevel level, SignBlockEntity sign, bool isFrontText, ItemStack stack, Player player);

    bool CanApplyToSign(SignText text, ItemStack stack, Player player) => text.HasMessage(player);
}

//InkSacItem an ink sac, maps to vanilla net.minecraft.world.item.InkSacItem
//Removes glowing text from a sign
public sealed class InkSacItem(string name) : Item, SignApplicator
{
    public override NacreCraft.Registry.Identifier Id => NacreCraft.Registry.Identifier.WithDefaultNamespace(name);

    public bool TryApplyToSign(ServerLevel level, SignBlockEntity sign, bool isFrontText, ItemStack stack, Player player)
    {
        if (!sign.GetText(isFrontText).HasGlowingText) return false;
        sign.UpdateText(text => text.SetHasGlowingText(false), isFrontText);
        stack.Shrink(1);
        return true;
    }
}

//GlowInkSacItem a glow ink sac, maps to vanilla net.minecraft.world.item.GlowInkSacItem
//Adds glowing text to a sign
public sealed class GlowInkSacItem(string name) : Item, SignApplicator
{
    public override NacreCraft.Registry.Identifier Id => NacreCraft.Registry.Identifier.WithDefaultNamespace(name);

    public bool TryApplyToSign(ServerLevel level, SignBlockEntity sign, bool isFrontText, ItemStack stack, Player player)
    {
        if (sign.GetText(isFrontText).HasGlowingText) return false;
        sign.UpdateText(text => text.SetHasGlowingText(true), isFrontText);
        stack.Shrink(1);
        return true;
    }
}
