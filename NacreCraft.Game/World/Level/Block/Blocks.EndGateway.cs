namespace NacreCraft.Game.World.Level.Block;

//EndGateway block registration, maps to vanilla Blocks.END_GATEWAY
public static partial class Blocks
{
    public static readonly EndGatewayBlock END_GATEWAY = new("end_gateway");

    //RegisterEndGateway registers the end gateway into the real block table
    private static void RegisterEndGateway(Dictionary<string, BlockBehaviour> real)
        => real["end_gateway"] = END_GATEWAY;
}
