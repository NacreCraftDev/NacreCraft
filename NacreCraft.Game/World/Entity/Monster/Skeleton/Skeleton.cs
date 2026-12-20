using NacreCraft.Nbt;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Monster.Skeleton;

//Skeleton a bow-wielding hostile skeleton that turns into a stray when frozen, maps to vanilla net.minecraft.world.entity.monster.skeleton.Skeleton
public class Skeleton : AbstractSkeleton
{
    private const int FreezeTime = 140;
    private const int ConversionTime = 300;

    private int _inPowderSnowTime;
    private int _conversionTime = -1;

    public Skeleton(EntityType<object> type) : base(type)
    {
    }

    public bool IsFreezeConverting() => _conversionTime >= 0;

    public override void Tick()
    {
        if (Level is ServerLevel serverLevel && !IsDeadOrDying)
        {
            if (IsInPowderSnow)
            {
                if (IsFreezeConverting())
                {
                    if (--_conversionTime < 0) ConvertToStray(serverLevel);
                }
                else if (++_inPowderSnowTime >= FreezeTime)
                {
                    _conversionTime = ConversionTime;
                }
            }
            else
            {
                _inPowderSnowTime = 0;
                _conversionTime = -1;
            }
        }
        base.Tick();
    }

    //ConvertToStray turns this skeleton into a stray, maps to vanilla doFreezeConversion
    private void ConvertToStray(ServerLevel level)
    {
        var stray = (Stray?)EntityTypes.STRAY.Create(level);
        if (stray is null) return;
        ConversionType.SINGLE.Convert(this, stray, ConversionParams.Single(this, true, true));
        stray.FinalizeSpawn(level, EntitySpawnReason.CONVERSION, null);
        level.AddEntity(stray);
        level.LevelEvent(1048, BlockPosition(), 0);
        Discard();
    }

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        tag.PutInt("StrayConversionTime", IsFreezeConverting() ? _conversionTime : -1);
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        _conversionTime = tag.GetIntOr("StrayConversionTime", -1);
        _inPowderSnowTime = 0;
    }
}
