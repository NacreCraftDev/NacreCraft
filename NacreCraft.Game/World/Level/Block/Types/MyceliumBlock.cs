using NacreCraft.Primitives;

namespace NacreCraft.Game.World.Level.Block;

//MyceliumBlock mycelium, maps to vanilla net.minecraft.world.level.block.MyceliumBlock
//Spreads over dirt like grass and reverts to dirt when covered; the client particle effect has no server-side hook here
public class MyceliumBlock : SpreadingSnowyBlock
{
    private readonly string _name;

    public MyceliumBlock(string name) : base(name, "dirt") => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);
}
