using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Animal;
using NacreCraft.Game.World.Entity.Ai.Targeting;
using NacreCraft.Game.World.Items;
using NacreCraft.Storage;
using EntityAttributes = NacreCraft.Registry.EntityAttribute.Attributes;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;

namespace NacreCraft.Game.World.Entity.Ai.Sensing;

//TemptingSensor finds the closest player holding a tempting item for the mob
//Maps to vanilla net.minecraft.world.entity.ai.sensing.TemptingSensor
public class TemptingSensor : Sensor<PathfinderMob>
{
    private static readonly TargetingConditions TemptTargeting = TargetingConditions.ForNonCombat().IgnoreLineOfSight();
    private readonly Func<PathfinderMob, ItemStack, bool> _temptations;

    public TemptingSensor(Func<ItemStack, bool> tt) : this((mob, stack) => tt(stack))
    {
    }

    private TemptingSensor(Func<PathfinderMob, ItemStack, bool> temptations)
        => _temptations = temptations;

    public static TemptingSensor ForAnimal()
        => new((mob, stack) => mob is NacreCraft.Game.World.Entity.Animal.Animal animal && animal.IsFood(stack));

    protected override void DoTickTyped(ServerLevel level, PathfinderMob body)
    {
        var brain = body.GetBrain();
        var range = body.GetAttributeValue(EntityAttributes.TemptRange);
        var targeting = TemptTargeting.Copy().Range(range);
        var nearest = level.GetEntitiesOfClass<Player>(body.BoundingBox.Inflate(range, range, range),
                player => !player.IsSpectator())
            .Where(player => targeting.Test(level, body, player))
            .Where(player => PlayerHoldingTemptation(body, player))
            .Where(player => !body.HasPassenger(player))
            .OrderBy(player => body.Pos.DistanceToSqr(player.Pos))
            .FirstOrDefault();
        if (nearest is not null) brain.SetMemory(MemoryModuleType.TemptingPlayer, nearest);
        else brain.EraseMemory(MemoryModuleType.TemptingPlayer);
    }

    private bool PlayerHoldingTemptation(PathfinderMob mob, Player player)
        => _temptations(mob, player.MainHandItem) || _temptations(mob, player.OffhandItem);

    public override IReadOnlyCollection<MemoryModuleType> Requires() => new MemoryModuleType[] { MemoryModuleType.TemptingPlayer };
}
