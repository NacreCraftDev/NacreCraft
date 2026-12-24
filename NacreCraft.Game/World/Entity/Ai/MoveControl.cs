using NacreCraft.Primitives;
using NacreCraft.Registry.EntityAttribute;
using NacreCraft.Util;

namespace NacreCraft.Game.World.Entity.Ai;

//MoveControl turns a wanted position into velocity for a mob, maps to vanilla net.minecraft.world.entity.ai.control.MoveControl
//NC has no separate strafe input layer, so the control writes horizontal velocity directly; the base entity physics still applies gravity and collisions
public class MoveControl : Control
{
    public const float MinSpeed = 5.0E-4f;
    public const float MinSpeedSqr = 2.5000003E-7f;
    protected const int MaxTurn = 90;

    public enum Operation
    {
        Wait,
        MoveTo,
        Strafe,
        Jumping,
    }

    protected readonly Mob Mob;
    protected double WantedX;
    protected double WantedY;
    protected double WantedZ;
    protected double SpeedModifier;
    protected float StrafeForwards;
    protected float StrafeRight;
    protected Operation CurrentOperation = Operation.Wait;

    public MoveControl(Mob mob) => Mob = mob;

    public bool HasWanted() => CurrentOperation == Operation.MoveTo;

    public double GetSpeedModifier() => SpeedModifier;

    public double GetWantedX() => WantedX;

    public double GetWantedY() => WantedY;

    public double GetWantedZ() => WantedZ;

    public void SetWantedPosition(double x, double y, double z, double speedModifier)
    {
        WantedX = x;
        WantedY = y;
        WantedZ = z;
        SpeedModifier = speedModifier;
        if (CurrentOperation != Operation.Jumping) CurrentOperation = Operation.MoveTo;
    }

    public void Strafe(float forwards, float right)
    {
        CurrentOperation = Operation.Strafe;
        StrafeForwards = forwards;
        StrafeRight = right;
        SpeedModifier = 0.25;
    }

    public void SetWait() => CurrentOperation = Operation.Wait;

    public virtual void Tick()
    {
        switch (CurrentOperation)
        {
            case Operation.Strafe:
                TickStrafe();
                break;
            case Operation.MoveTo:
                TickMoveTo();
                break;
            case Operation.Jumping:
                TickJumping();
                break;
            default:
                Mob.SetZza(0f);
                break;
        }
    }

    private void TickStrafe()
    {
        var speed = (float)SpeedModifier * (float)Mob.GetAttributeValue(Attributes.MovementSpeed);
        var forwards = StrafeForwards;
        var right = StrafeRight;
        var length = MathF.Sqrt(forwards * forwards + right * right);
        if (length < 1f) length = 1f;
        var scale = speed / length;
        forwards *= scale;
        right *= scale;
        var sin = MathF.Sin(Mob.YRot * (MathF.PI / 180f));
        var cos = MathF.Cos(Mob.YRot * (MathF.PI / 180f));
        var dx = forwards * cos - right * sin;
        var dz = right * cos + forwards * sin;
        if (!IsWalkable(dx, dz))
        {
            StrafeForwards = 1f;
            StrafeRight = 0f;
        }
        Mob.SetSpeed(speed);
        Mob.SetZza(StrafeForwards);
        Mob.SetXxa(StrafeRight);
        Mob.Velocity = new Vec3(dx, Mob.Velocity.Y, dz);
        CurrentOperation = Operation.Wait;
    }

    private void TickMoveTo()
    {
        CurrentOperation = Operation.Wait;
        var xd = WantedX - Mob.Pos.X;
        var zd = WantedZ - Mob.Pos.Z;
        var yd = WantedY - Mob.Pos.Y;
        var distanceSqr = xd * xd + yd * yd + zd * zd;
        if (distanceSqr < MinSpeedSqr)
        {
            Mob.SetZza(0f);
            Mob.Velocity = new Vec3(0.0, Mob.Velocity.Y, 0.0);
            return;
        }
        var targetYaw = (float)(Mth.Atan2(zd, xd) * (180.0 / Math.PI)) - 90f;
        Mob.YRot = ((Control)this).RotateTowards(Mob.YRot, targetYaw, MaxTurn);
        var speed = (float)SpeedModifier * (float)Mob.GetAttributeValue(Attributes.MovementSpeed);
        var horizontal = MathF.Sqrt((float)(xd * xd + zd * zd));
        if (horizontal > 1.0E-4f)
            Mob.Velocity = new Vec3(xd / horizontal * speed, Mob.Velocity.Y, zd / horizontal * speed);
        Mob.SetSpeed(speed);
        if (yd > Mob.MaxUpStep && xd * xd + zd * zd < Math.Max(1f, (float)Mob.Width))
        {
            Mob.GetJumpControl().Jump();
            CurrentOperation = Operation.Jumping;
        }
    }

    private void TickJumping()
    {
        Mob.SetSpeed((float)(SpeedModifier * Mob.GetAttributeValue(Attributes.MovementSpeed)));
        if (Mob.OnGround || Mob.IsInWater) CurrentOperation = Operation.Wait;
    }

    private bool IsWalkable(float dx, float dz)
    {
        var nodeEvaluator = Mob.GetNavigation().GetNodeEvaluator();
        return nodeEvaluator is null || nodeEvaluator.GetPathType(Mob,
            new BlockPos(Mth.Floor(Mob.Pos.X + dx), Mth.Floor(Mob.Pos.Y), Mth.Floor(Mob.Pos.Z + dz)))
            == NacreCraft.Game.World.Pathfinder.PathType.WALKABLE;
    }
}
