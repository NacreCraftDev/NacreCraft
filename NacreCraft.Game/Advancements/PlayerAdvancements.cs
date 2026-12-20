using NacreCraft.Registry;

namespace NacreCraft.Game.Advancements;

//PlayerAdvancements per-player advancement progress and trigger listeners, maps to vanilla net.minecraft.advancements.PlayerAdvancements
public sealed class PlayerAdvancements
{
    public sealed record Listener(Advancement Advancement, string Name, CriterionTriggerInstance Instance);

    private readonly Dictionary<Identifier, AdvancementProgress> _progress = new();
    private readonly Dictionary<CriterionTrigger, List<Listener>> _listeners = new();
    private readonly HashSet<Identifier> _completed = new();

    //Completed fires once when an advancement first becomes done
    public event Action<Advancement>? Completed;

    //SelectedTab last opened advancement tab reported by the client
    public Identifier? SelectedTab { get; private set; }

    //SetSelectedTab records the opened advancement tab, maps to vanilla PlayerAdvancements.setSelectedTab
    public void SetSelectedTab(Identifier tab) => SelectedTab = tab;

    //Register starts listening for an advancement's criteria, maps to PlayerAdvancements.registerListeners
    public void Register(Advancement advancement)
    {
        if (_progress.ContainsKey(advancement.Id)) return;
        _progress[advancement.Id] = new AdvancementProgress();
        foreach (var (name, criterion) in advancement.Criteria)
        {
            if (!_listeners.TryGetValue(criterion.Trigger, out var listeners))
                _listeners[criterion.Trigger] = listeners = new List<Listener>();
            listeners.Add(new Listener(advancement, name, criterion.Instance));
        }
    }

    public AdvancementProgress? GetProgress(Advancement advancement)
        => _progress.GetValueOrDefault(advancement.Id);

    public bool IsDone(Advancement advancement)
        => _progress.TryGetValue(advancement.Id, out var progress) && progress.IsDone(advancement);

    //Grant marks one criterion done, maps to AdvancementProgress.grantProgress plus the completion callback
    public bool Grant(Advancement advancement, string criterion)
    {
        if (!_progress.TryGetValue(advancement.Id, out var progress)) return false;
        if (!progress.Grant(criterion)) return false;
        if (!progress.IsDone(advancement) || !_completed.Add(advancement.Id)) return true;
        Completed?.Invoke(advancement);
        return true;
    }

    public IEnumerable<Listener> GetListeners(CriterionTrigger trigger)
        => _listeners.TryGetValue(trigger, out var listeners) ? listeners : Enumerable.Empty<Listener>();
}
