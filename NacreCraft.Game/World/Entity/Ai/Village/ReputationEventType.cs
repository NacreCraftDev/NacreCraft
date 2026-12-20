namespace NacreCraft.Game.World.Entity.Ai.Village;

//ReputationEventType village reputation event kinds, maps to vanilla net.minecraft.world.entity.ai.village.ReputationEventType
public sealed class ReputationEventType
{
    public static readonly ReputationEventType ZombieVillagerCured = new("zombie_villager_cured");
    public static readonly ReputationEventType GolemKilled = new("golem_killed");
    public static readonly ReputationEventType VillagerHurt = new("villager_hurt");
    public static readonly ReputationEventType VillagerKilled = new("villager_killed");
    public static readonly ReputationEventType Trade = new("trade");

    public string Id { get; }

    private ReputationEventType(string id) => Id = id;

    public override string ToString() => Id;
}
