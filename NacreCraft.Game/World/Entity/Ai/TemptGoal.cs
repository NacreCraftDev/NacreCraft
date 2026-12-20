using NacreCraft.Game.World.Items;
using NacreCraft.Primitives;
using NacreCraft.Registry.EntityAttribute;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Ai;

//TemptGoal makes a mob follow a player holding a tempting item, maps to vanilla net.minecraft.world.entity.ai.goal.TemptGoal
//Player finding uses the level entity query; TargetingConditions and line-of-sight checks are not ported
public class TemptGoal : Goal
{
    protected readonly Mob Mob;
    protected readonly double SpeedModifier;
    protected Player? Player;
    private readonly Func<ItemStack, bool> _items;
    private readonly bool _canScare;
    private readonly double _stopDistance;
    private int _calmDown;
    private bool _isRunning;
    private double _px;
    private double _py;
    private double _pz;
    private double _pRotX;
    private double _pRotY;

    public TemptGoal(PathfinderMob mob, double speedModifier, Func<ItemStack, bool> items, bool canScare)
        : this(mob, speedModifier, items, canScare, 2.5)
    {
    }

    public TemptGoal(Mob mob, double speedModifier, Func<ItemStack, bool> items, bool canScare, double stopDistance)
    {
        Mob = mob;
        SpeedModifier = speedModifier;
        _items = items;
        _canScare = canScare;
        _stopDistance = stopDistance;
        SetFlags(Flag.Move | Flag.Look);
    }

    public override bool CanUse()
    {
        if (_calmDown > 0)
        {
            _calmDown--;
            return false;
        }
        Player = FindNearestPlayer();
        return Player is not null;
    }

    private Player? FindNearestPlayer()
    {
        if (Mob.Level is not ServerLevel level) return null;
        var range = Mob.GetAttributeValue(Attributes.TemptRange);
        var candidates = level.GetEntitiesOfClass<Player>(Mob.BoundingBox.Inflate(range, 3.0, range));
        Player? nearest = null;
        var closest = double.MaxValue;
        foreach (var candidate in candidates)
        {
            if (candidate.IsRemoved || !ShouldFollow(candidate)) continue;
            var distance = Mob.Pos.DistanceToSqr(candidate.Pos);
            if (distance >= closest) continue;
            closest = distance;
            nearest = candidate;
        }
        return nearest;
    }

    private bool ShouldFollow(Player player) => _items(player.MainHandItem) || _items(player.OffhandItem);

    public override bool CanContinueToUse()
    {
        if (Player is null) return false;
        if (_canScare)
        {
            if (Mob.Pos.DistanceToSqr(Player.Pos) >= 36.0)
            {
                _px = Player.Pos.X;
                _py = Player.Pos.Y;
                _pz = Player.Pos.Z;
            }
            else if (Player.Pos.DistanceToSqr(new Vec3(_px, _py, _pz)) > 0.01
                     || Math.Abs(Player.XRot - _pRotX) > 5.0 || Math.Abs(Player.YRot - _pRotY) > 5.0)
            {
                return false;
            }
            _pRotX = Player.XRot;
            _pRotY = Player.YRot;
        }
        return FindNearestPlayer() is not null;
    }

    protected virtual bool CanScare() => _canScare;

    public override void Start()
    {
        if (Player is null) return;
        _px = Player.Pos.X;
        _py = Player.Pos.Y;
        _pz = Player.Pos.Z;
        _isRunning = true;
    }

    public override void Stop()
    {
        Player = null;
        StopNavigation();
        _calmDown = ReducedTickDelay(100);
        _isRunning = false;
    }

    public override void Tick()
    {
        if (Player is null) return;
        Mob.GetLookControl().SetLookAt(Player, Mob.GetMaxHeadYRot() + 20, Mob.GetMaxHeadXRot());
        if (Mob.Pos.DistanceToSqr(Player.Pos) < _stopDistance * _stopDistance) StopNavigation();
        else NavigateTowards(Player);
    }

    protected virtual void StopNavigation() => Mob.GetNavigation().Stop();

    protected virtual void NavigateTowards(Player player) => Mob.GetNavigation().MoveTo(player, SpeedModifier);

    public bool IsRunning() => _isRunning;
}
