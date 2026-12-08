using NacreCraft.Game.Server;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Items;

//ItemCooldowns per-item cooldown tracker, maps to vanilla net.minecraft.world.item.ItemCooldowns
//Cooldowns are keyed by cooldown group (the use_cooldown component or the item id) and tick down with the player
public class ItemCooldowns
{
    private readonly Dictionary<Identifier, CooldownInstance> _cooldowns = new();
    private int _tickCount;

    public bool IsOnCooldown(ItemStack item) => GetCooldownPercent(item, 0f) > 0f;

    public float GetCooldownPercent(ItemStack item, float partialTick)
    {
        var group = GetCooldownGroup(item);
        if (!_cooldowns.TryGetValue(group, out var cooldown)) return 0f;
        var duration = cooldown.EndTime - cooldown.StartTime;
        var remaining = cooldown.EndTime - (_tickCount + partialTick);
        if (duration <= 0) return 0f;
        return Math.Clamp(remaining / duration, 0f, 1f);
    }

    public void Tick()
    {
        _tickCount++;
        if (_cooldowns.Count == 0) return;
        foreach (var group in _cooldowns.Where(pair => pair.Value.EndTime <= _tickCount).Select(pair => pair.Key).ToList())
        {
            _cooldowns.Remove(group);
            OnCooldownEnded(group);
        }
    }

    //GetCooldownGroup the use_cooldown group, falling back to the item id, maps to vanilla getCooldownGroup
    public Identifier GetCooldownGroup(ItemStack item)
    {
        var component = item.Get<object>(DataComponents.USE_COOLDOWN) as UseCooldown;
        var defaultGroup = BuiltInRegistries.ITEM.GetKey(item.GetItem()) ?? item.GetItem().Id;
        return component is { CooldownGroup.IsPresent: true } ? component.CooldownGroup.Get() : defaultGroup;
    }

    public void AddCooldown(ItemStack item, int time) => AddCooldown(GetCooldownGroup(item), time);

    public void AddCooldown(Identifier cooldownGroup, int time)
    {
        _cooldowns[cooldownGroup] = new CooldownInstance(_tickCount, _tickCount + time);
        OnCooldownStarted(cooldownGroup, time);
    }

    public void RemoveCooldown(Identifier cooldownGroup)
    {
        _cooldowns.Remove(cooldownGroup);
        OnCooldownEnded(cooldownGroup);
    }

    protected virtual void OnCooldownStarted(Identifier cooldownGroup, int duration)
    {
    }

    protected virtual void OnCooldownEnded(Identifier cooldownGroup)
    {
    }

    private sealed record CooldownInstance(int StartTime, int EndTime);
}

//ServerItemCooldowns server-side cooldowns that sync the client, maps to vanilla net.minecraft.world.item.ServerItemCooldowns
public sealed class ServerItemCooldowns(ServerPlayer player) : ItemCooldowns
{
    protected override void OnCooldownStarted(Identifier cooldownGroup, int duration)
    {
        base.OnCooldownStarted(cooldownGroup, duration);
        player.Connection.Send(new ClientboundCooldownPacket(cooldownGroup, duration));
    }

    protected override void OnCooldownEnded(Identifier cooldownGroup)
    {
        base.OnCooldownEnded(cooldownGroup);
        player.Connection.Send(new ClientboundCooldownPacket(cooldownGroup, 0));
    }
}
