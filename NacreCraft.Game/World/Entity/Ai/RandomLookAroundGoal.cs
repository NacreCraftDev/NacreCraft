namespace NacreCraft.Game.World.Entity.Ai;

//RandomLookAroundGoal turns the mob's head to a random nearby direction, maps to vanilla net.minecraft.world.entity.ai.goal.RandomLookAroundGoal
public class RandomLookAroundGoal : Goal
{
    private readonly Mob _mob;
    private double _relX;
    private double _relZ;
    private int _lookTime;

    public RandomLookAroundGoal(Mob mob)
    {
        _mob = mob;
        SetFlags(Flag.Move | Flag.Look);
    }

    public override bool CanUse() => _mob.GetRandom().NextFloat() < 0.02f;

    public override bool CanContinueToUse() => _lookTime >= 0;

    public override void Start()
    {
        var randomAngle = Math.PI * 2.0 * _mob.GetRandom().NextDouble();
        _relX = Math.Cos(randomAngle);
        _relZ = Math.Sin(randomAngle);
        _lookTime = 20 + _mob.GetRandom().NextInt(20);
    }

    public override bool RequiresUpdateEveryTick() => true;

    public override void Tick()
    {
        _lookTime--;
        _mob.GetLookControl().SetLookAt(_mob.Pos.X + _relX, _mob.Pos.Y + _mob.EyeHeight, _mob.Pos.Z + _relZ);
    }
}
