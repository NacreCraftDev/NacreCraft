using NacreCraft.Primitives;
using NacreCraft.Util;

namespace NacreCraft.Game.World.Entity.Ai;

//LookControl rotates the mob's head toward a wanted point, maps to vanilla net.minecraft.world.entity.ai.control.LookControl
//NC has no separate head/body rotation fields, so the body yaw and pitch are the visible rotation
public class LookControl : Control
{
    protected readonly Mob Mob;
    protected float YMaxRotSpeed;
    protected float XMaxRotAngle;
    protected int LookAtCooldown;
    protected double WantedX;
    protected double WantedY;
    protected double WantedZ;

    public LookControl(Mob mob) => Mob = mob;

    public void SetLookAt(Vec3 position) => SetLookAt(position.X, position.Y, position.Z);

    public void SetLookAt(NacreCraft.Registry.Entity target)
        => SetLookAt(target.Pos.X, target.Pos.Y + target.EyeHeight, target.Pos.Z);

    public void SetLookAt(NacreCraft.Registry.Entity target, float yMaxRotSpeed, float xMaxRotAngle)
        => SetLookAt(target.Pos.X, target.Pos.Y + target.EyeHeight, target.Pos.Z, yMaxRotSpeed, xMaxRotAngle);

    public void SetLookAt(double x, double y, double z)
        => SetLookAt(x, y, z, Mob.GetHeadRotSpeed(), Mob.GetMaxHeadXRot());

    public void SetLookAt(double x, double y, double z, float yMaxRotSpeed, float xMaxRotAngle)
    {
        WantedX = x;
        WantedY = y;
        WantedZ = z;
        YMaxRotSpeed = yMaxRotSpeed;
        XMaxRotAngle = xMaxRotAngle;
        LookAtCooldown = 2;
    }

    public void Tick()
    {
        if (ResetXRotOnTick()) Mob.XRot = 0f;
        if (LookAtCooldown > 0)
        {
            LookAtCooldown--;
            if (GetYRotD() is { } yaw)
                Mob.YRot = ((Control)this).RotateTowards(Mob.YRot, yaw, YMaxRotSpeed);
            if (GetXRotD() is { } pitch)
                Mob.XRot = ((Control)this).RotateTowards(Mob.XRot, pitch, XMaxRotAngle);
        }
        if (Mob.NavigationOrNull is { } navigation && !navigation.IsDone())
            Mob.YRot = Mth.RotateIfNecessary(Mob.YRot, Mob.YRot, Mob.GetMaxHeadYRot());
    }

    protected virtual bool ResetXRotOnTick() => true;

    public bool IsLookingAtTarget() => LookAtCooldown > 0;

    public double GetWantedX() => WantedX;

    public double GetWantedY() => WantedY;

    public double GetWantedZ() => WantedZ;

    protected float? GetXRotD()
    {
        var xd = WantedX - Mob.Pos.X;
        var yd = WantedY - (Mob.Pos.Y + Mob.EyeHeight);
        var zd = WantedZ - Mob.Pos.Z;
        var horizontal = Math.Sqrt(xd * xd + zd * zd);
        return Math.Abs(yd) > 9.999999747378752E-6 || Math.Abs(horizontal) > 9.999999747378752E-6
            ? (float)-(Mth.Atan2(yd, horizontal) * (180.0 / Math.PI))
            : null;
    }

    protected float? GetYRotD()
    {
        var xd = WantedX - Mob.Pos.X;
        var zd = WantedZ - Mob.Pos.Z;
        return Math.Abs(zd) > 9.999999747378752E-6 || Math.Abs(xd) > 9.999999747378752E-6
            ? (float)(Mth.Atan2(zd, xd) * (180.0 / Math.PI)) - 90f
            : null;
    }
}
