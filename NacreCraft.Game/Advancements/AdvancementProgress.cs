namespace NacreCraft.Game.Advancements;

//AdvancementProgress the per-player criteria completion of one advancement, maps to vanilla net.minecraft.advancements.AdvancementProgress
public sealed class AdvancementProgress
{
    private readonly HashSet<string> _done = new();

    public bool Grant(string criterion)
    {
        if (!_done.Add(criterion)) return false;
        return true;
    }

    public bool IsDone(string criterion) => _done.Contains(criterion);

    public bool IsDone(Advancement advancement)
        => advancement.RequiresAll
            ? advancement.Criteria.Keys.All(_done.Contains)
            : advancement.Criteria.Keys.Any(_done.Contains);

    public IReadOnlyCollection<string> CompletedCriteria => _done;

    public int CountCompleted => _done.Count;
}
