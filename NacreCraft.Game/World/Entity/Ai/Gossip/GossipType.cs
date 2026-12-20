namespace NacreCraft.Game.World.Entity.Ai.Gossip;

//GossipType villager gossip categories and their weights, maps to vanilla net.minecraft.world.entity.ai.gossip.GossipType
public sealed class GossipType
{
    public const int ReputationChangePerEvent = 25;
    public const int ReputationChangePerEverlastingMemory = 20;
    public const int ReputationChangePerTrade = 2;

    public static readonly GossipType MajorNegative = new("major_negative", -5, 100, 10, 10);
    public static readonly GossipType MinorNegative = new("minor_negative", -1, 200, 20, 20);
    public static readonly GossipType MinorPositive = new("minor_positive", 1, 25, 1, 5);
    public static readonly GossipType MajorPositive = new("major_positive", 5, 20, 0, 20);
    public static readonly GossipType Trading = new("trading", 1, 25, 2, 20);

    public static readonly IReadOnlyList<GossipType> Values = new[]
    {
        MajorNegative, MinorNegative, MinorPositive, MajorPositive, Trading,
    };

    public string Id { get; }
    public int Weight { get; }
    public int Max { get; }
    public int DecayPerDay { get; }
    public int DecayPerTransfer { get; }

    private GossipType(string id, int weight, int max, int decayPerDay, int decayPerTransfer)
    {
        Id = id;
        Weight = weight;
        Max = max;
        DecayPerDay = decayPerDay;
        DecayPerTransfer = decayPerTransfer;
    }

    public static GossipType? ById(string id)
    {
        foreach (var value in Values)
            if (value.Id == id) return value;
        return null;
    }

    public override string ToString() => Id;
}
