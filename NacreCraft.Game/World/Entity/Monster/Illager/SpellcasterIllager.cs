using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Entity.Ai;
using NacreCraft.Game.World.Level;
using NacreCraft.Nbt;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Monster.Illager;

//SpellcasterIllager spell-casting illager base, maps to vanilla net.minecraft.world.entity.monster.illager.SpellcasterIllager
//Casting particles and the vanilla spell goal pair are simplified to a synced spell id and tick count
public abstract class SpellcasterIllager : AbstractIllager
{
    //Vanilla 26.2 stores the spell id as BYTE metadata id 17
    private static readonly EntityDataAccessor<byte> DataSpellCastingId = new(17, EntityDataSerializers.Byte);

    protected int SpellCastingTickCount;
    private IllagerSpell _currentSpell = IllagerSpell.None;

    public enum IllagerSpell
    {
        None = 0,
        SummonVex = 1,
        Fangs = 2,
        Wololo = 3,
        Disappear = 4,
        Blindness = 5,
    }

    protected SpellcasterIllager(EntityType<object> type) : base(type)
    {
        SyncedData.Define(DataSpellCastingId, (byte)0);
    }

    protected abstract SoundEvent GetCastingSoundEvent();

    public override IllagerArmPose GetArmPose()
    {
        if (IsCastingSpell()) return IllagerArmPose.Spellcasting;
        if (IsCelebrating()) return IllagerArmPose.Celebrating;
        return IllagerArmPose.Crossed;
    }

    public bool IsCastingSpell() => SpellCastingTickCount > 0 || SyncedData.Get(DataSpellCastingId) > 0;

    public void SetIsCastingSpell(IllagerSpell spell)
    {
        _currentSpell = spell;
        SyncedData.Set(DataSpellCastingId, (byte)(int)spell);
    }

    protected IllagerSpell GetCurrentSpell() => _currentSpell;

    protected override void CustomServerAiStep()
    {
        base.CustomServerAiStep();
        if (SpellCastingTickCount > 0) SpellCastingTickCount--;
    }

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        tag.PutInt("SpellTicks", SpellCastingTickCount);
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        SpellCastingTickCount = tag.GetIntOr("SpellTicks", 0);
    }

    public class SpellcasterCastingSpellGoal : Goal
    {
        private readonly SpellcasterIllager _caster;

        public SpellcasterCastingSpellGoal(SpellcasterIllager caster)
        {
            _caster = caster;
            SetFlags(Flag.Move | Flag.Look);
        }

        public override bool CanUse() => _caster.SpellCastingTickCount > 0;

        public override void Start()
        {
            base.Start();
            _caster.GetNavigation().Stop();
        }

        public override void Stop()
        {
            base.Stop();
            _caster.SetIsCastingSpell(IllagerSpell.None);
        }

        public override void Tick()
        {
            if (_caster.GetTarget() is { } target)
                _caster.LookControl.SetLookAt(target, _caster.GetMaxHeadYRot(), _caster.GetMaxHeadXRot());
        }
    }

    public abstract class SpellcasterUseSpellGoal : Goal
    {
        protected readonly SpellcasterIllager Caster;
        protected int AttackWarmupDelay;
        protected int NextAttackTickCount;

        protected SpellcasterUseSpellGoal(SpellcasterIllager caster) => Caster = caster;

        protected abstract void PerformSpellCasting();

        protected abstract int GetCastingTime();

        protected abstract int GetCastingInterval();

        protected abstract SoundEvent? GetSpellPrepareSound();

        protected abstract IllagerSpell GetSpell();

        protected virtual int GetCastWarmupTime() => 20;

        public override bool CanUse()
        {
            var target = Caster.GetTarget();
            return target is not null && target.IsAlive() && !Caster.IsCastingSpell()
                   && Caster.TickCount >= NextAttackTickCount;
        }

        public override bool CanContinueToUse()
        {
            var target = Caster.GetTarget();
            return target is not null && target.IsAlive() && AttackWarmupDelay > 0;
        }

        public override bool RequiresUpdateEveryTick() => true;

        public override void Start()
        {
            AttackWarmupDelay = AdjustedTickDelay(GetCastWarmupTime());
            Caster.SpellCastingTickCount = GetCastingTime();
            NextAttackTickCount = Caster.TickCount + GetCastingInterval();
            var sound = GetSpellPrepareSound();
            if (sound is not null) Caster.PlaySound(sound, 1f, 1f);
            Caster.SetIsCastingSpell(GetSpell());
        }

        public override void Tick()
        {
            AttackWarmupDelay--;
            if (AttackWarmupDelay != 0) return;
            PerformSpellCasting();
            Caster.PlaySound(Caster.GetCastingSoundEvent(), 1f, 1f);
        }
    }
}
