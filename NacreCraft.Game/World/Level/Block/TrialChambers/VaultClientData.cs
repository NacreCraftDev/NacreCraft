using NacreCraft.Util;

namespace NacreCraft.Game.World.Level.Block;

//VaultClientData client display item spin state, maps to vanilla net.minecraft.world.level.block.entity.vault.VaultClientData
public sealed class VaultClientData
{
    public const float RotationSpeed = 10.0f;

    public float CurrentSpin { get; private set; }

    public float PreviousSpin { get; private set; }

    public void UpdateDisplayItemSpin()
    {
        PreviousSpin = CurrentSpin;
        CurrentSpin = Mth.WrapDegrees(CurrentSpin + RotationSpeed);
    }
}
