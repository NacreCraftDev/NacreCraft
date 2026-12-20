using NacreCraft.Registry;

namespace NacreCraft.Game.Advancements;

//Advancement one advancement definition, maps to the criteria/requirements half of vanilla net.minecraft.advancements.Advancement
//Display data, rewards, telemetry and parent linkage are not needed by the trigger runtime and stay for the data-load batch
public sealed class Advancement
{
    public Advancement(Identifier id, IReadOnlyDictionary<string, Criterion> criteria, bool requiresAll = true)
    {
        Id = id;
        Criteria = criteria;
        RequiresAll = requiresAll;
    }

    public Identifier Id { get; }

    public IReadOnlyDictionary<string, Criterion> Criteria { get; }

    //RequiresAll whether every criterion is needed; false means any one criterion completes the advancement
    public bool RequiresAll { get; }
}
