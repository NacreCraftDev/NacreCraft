using NacreCraft.Registry;
using AttributeSupplier = NacreCraft.Registry.EntityAttribute.AttributeSupplier;
using EntityAttributes = NacreCraft.Registry.EntityAttribute.Attributes;

namespace NacreCraft.Game.World.Entity;

//DefaultAttributes map from entity type to its default attribute table, maps to vanilla DefaultAttributes
//Layering follows vanilla: living base -> mob -> animal/monster -> specific species, each layer builds on the previous
//Both sides share the same table; client entities look it up by type and already have initial attributes locally, the server only resends when attributes were changed
public static class DefaultAttributes
{
    //Suppliers entity type to default table, the key is the same type instance in the registry
    private static readonly Dictionary<EntityType<object>, AttributeSupplier> Suppliers = new();
    private static bool _bootstrapped;

    //GetSupplier returns the attribute default table of an entity type, null when the type has no attributes, maps to vanilla getSupplier
    public static AttributeSupplier? GetSupplier(EntityType<object> type) => Suppliers.GetValueOrDefault(type);

    //HasSupplier whether the type has registered attributes, maps to vanilla hasSupplier
    public static bool HasSupplier(EntityType<object> type) => Suppliers.ContainsKey(type);

    //Bootstrap wires up the default tables of built-in types, must run before any entity is constructed, idempotent
    public static void Bootstrap()
    {
        if (_bootstrapped) return;
        _bootstrapped = true;
        Suppliers[EntityTypes.BAT] = CreateMobAttributes()
            .Add(EntityAttributes.MaxHealth, 6.0).Build();
        Suppliers[EntityTypes.BEE] = CreateAnimalAttributes()
            .Add(EntityAttributes.MaxHealth, 10.0)
            .Add(EntityAttributes.FlyingSpeed, 0.6)
            .Add(EntityAttributes.MovementSpeed, 0.3)
            .Add(EntityAttributes.AttackDamage, 2.0).Build();
        Suppliers[EntityTypes.CREAKING] = CreateMonsterAttributes()
            .Add(EntityAttributes.MaxHealth, 1.0)
            .Add(EntityAttributes.MovementSpeed, 0.4)
            .Add(EntityAttributes.AttackDamage, 3.0)
            .Add(EntityAttributes.FollowRange, 32.0)
            .Add(EntityAttributes.StepHeight, 1.0625).Build();
        Suppliers[EntityTypes.PIG] = CreateAnimalAttributes()
            .Add(EntityAttributes.MaxHealth, 10.0)
            .Add(EntityAttributes.MovementSpeed, 0.25).Build();
        Suppliers[EntityTypes.COW] = CreateAnimalAttributes()
            .Add(EntityAttributes.MaxHealth, 10.0)
            .Add(EntityAttributes.MovementSpeed, 0.2).Build();
        Suppliers[EntityTypes.CHICKEN] = CreateAnimalAttributes()
            .Add(EntityAttributes.MaxHealth, 4.0)
            .Add(EntityAttributes.MovementSpeed, 0.25).Build();
        Suppliers[EntityTypes.MOOSHROOM] = CreateAnimalAttributes()
            .Add(EntityAttributes.MaxHealth, 10.0)
            .Add(EntityAttributes.MovementSpeed, 0.2).Build();
        Suppliers[EntityTypes.SHEEP] = CreateAnimalAttributes()
            .Add(EntityAttributes.MaxHealth, 8.0)
            .Add(EntityAttributes.MovementSpeed, 0.23).Build();
        Suppliers[EntityTypes.POLAR_BEAR] = CreateAnimalAttributes()
            .Add(EntityAttributes.MaxHealth, 30.0)
            .Add(EntityAttributes.FollowRange, 20.0)
            .Add(EntityAttributes.MovementSpeed, 0.25)
            .Add(EntityAttributes.AttackDamage, 6.0).Build();
        Suppliers[EntityTypes.SQUID] = CreateMobAttributes()
            .Add(EntityAttributes.MaxHealth, 10.0).Build();
        Suppliers[EntityTypes.GLOW_SQUID] = CreateMobAttributes()
            .Add(EntityAttributes.MaxHealth, 10.0).Build();
        Suppliers[EntityTypes.SPIDER] = CreateMonsterAttributes()
            .Add(EntityAttributes.MaxHealth, 16.0)
            .Add(EntityAttributes.MovementSpeed, 0.3)
            .Add(EntityAttributes.AttackDamage, 2.0).Build();
        Suppliers[EntityTypes.CAVE_SPIDER] = CreateMonsterAttributes()
            .Add(EntityAttributes.MaxHealth, 12.0)
            .Add(EntityAttributes.MovementSpeed, 0.3)
            .Add(EntityAttributes.AttackDamage, 2.0).Build();
        Suppliers[EntityTypes.ENDERMITE] = CreateMonsterAttributes()
            .Add(EntityAttributes.MaxHealth, 8.0)
            .Add(EntityAttributes.MovementSpeed, 0.25)
            .Add(EntityAttributes.AttackDamage, 2.0).Build();
        Suppliers[EntityTypes.SILVERFISH] = CreateMonsterAttributes()
            .Add(EntityAttributes.MaxHealth, 8.0)
            .Add(EntityAttributes.MovementSpeed, 0.25)
            .Add(EntityAttributes.AttackDamage, 1.0).Build();
        Suppliers[EntityTypes.CREEPER] = CreateMonsterAttributes()
            .Add(EntityAttributes.MaxHealth, 20.0)
            .Add(EntityAttributes.MovementSpeed, 0.25).Build();
        Suppliers[EntityTypes.SKELETON] = CreateMonsterAttributes()
            .Add(EntityAttributes.MaxHealth, 20.0)
            .Add(EntityAttributes.MovementSpeed, 0.25).Build();
        Suppliers[EntityTypes.STRAY] = CreateMonsterAttributes()
            .Add(EntityAttributes.MaxHealth, 20.0)
            .Add(EntityAttributes.MovementSpeed, 0.25).Build();
        Suppliers[EntityTypes.BOGGED] = CreateMonsterAttributes()
            .Add(EntityAttributes.MaxHealth, 16.0)
            .Add(EntityAttributes.MovementSpeed, 0.25).Build();
        Suppliers[EntityTypes.PARCHED] = CreateMonsterAttributes()
            .Add(EntityAttributes.MaxHealth, 16.0)
            .Add(EntityAttributes.MovementSpeed, 0.25).Build();
        Suppliers[EntityTypes.WITHER_SKELETON] = CreateMonsterAttributes()
            .Add(EntityAttributes.MaxHealth, 20.0)
            .Add(EntityAttributes.MovementSpeed, 0.25)
            .Add(EntityAttributes.AttackDamage, 4.0).Build();
        Suppliers[EntityTypes.HUSK] = CreateMonsterAttributes()
            .Add(EntityAttributes.MaxHealth, 20.0)
            .Add(EntityAttributes.FollowRange, 35.0)
            .Add(EntityAttributes.MovementSpeed, 0.23)
            .Add(EntityAttributes.AttackDamage, 3.0)
            .Add(EntityAttributes.Armor, 2.0).Build();
        Suppliers[EntityTypes.DROWNED] = CreateMonsterAttributes()
            .Add(EntityAttributes.MaxHealth, 20.0)
            .Add(EntityAttributes.FollowRange, 35.0)
            .Add(EntityAttributes.MovementSpeed, 0.23)
            .Add(EntityAttributes.AttackDamage, 3.0)
            .Add(EntityAttributes.Armor, 2.0).Build();
        Suppliers[EntityTypes.ZOMBIE_VILLAGER] = CreateMonsterAttributes()
            .Add(EntityAttributes.MaxHealth, 20.0)
            .Add(EntityAttributes.FollowRange, 35.0)
            .Add(EntityAttributes.MovementSpeed, 0.23)
            .Add(EntityAttributes.AttackDamage, 3.0)
            .Add(EntityAttributes.Armor, 2.0).Build();
        Suppliers[EntityTypes.ZOMBIFIED_PIGLIN] = CreateMonsterAttributes()
            .Add(EntityAttributes.MaxHealth, 20.0)
            .Add(EntityAttributes.FollowRange, 35.0)
            .Add(EntityAttributes.MovementSpeed, 0.23)
            .Add(EntityAttributes.AttackDamage, 5.0)
            .Add(EntityAttributes.Armor, 2.0).Build();
        Suppliers[EntityTypes.ZOMBIE] = CreateMonsterAttributes()
            .Add(EntityAttributes.FollowRange, 35.0)
            .Add(EntityAttributes.MovementSpeed, 0.23)
            .Add(EntityAttributes.AttackDamage, 3.0)
            .Add(EntityAttributes.Armor, 2.0)
            .Add(EntityAttributes.SpawnReinforcements).Build();
        Suppliers[EntityTypes.VILLAGER] = CreateMobAttributes()
            .Add(EntityAttributes.MovementSpeed, 0.5)
            .Build();
        Suppliers[EntityTypes.WANDERING_TRADER] = CreateMobAttributes()
            .Add(EntityAttributes.MovementSpeed, 0.5)
            .Build();
        Suppliers[EntityTypes.TRADER_LLAMA] = CreateAnimalAttributes()
            .Add(EntityAttributes.MaxHealth, 53.0)
            .Add(EntityAttributes.MovementSpeed, 0.175)
            .Add(EntityAttributes.JumpStrength, 0.5)
            .Add(EntityAttributes.StepHeight, 1.0)
            .Add(EntityAttributes.SafeFallDistance, 6.0)
            .Add(EntityAttributes.FallDamageMultiplier, 0.5)
            .Build();
        Suppliers[EntityTypes.BLAZE] = CreateMonsterAttributes()
            .Add(EntityAttributes.MaxHealth, 20.0)
            .Add(EntityAttributes.AttackDamage, 6.0)
            .Add(EntityAttributes.MovementSpeed, 0.23)
            .Add(EntityAttributes.FollowRange, 48.0).Build();
        Suppliers[EntityTypes.GUARDIAN] = CreateMonsterAttributes()
            .Add(EntityAttributes.MaxHealth, 30.0)
            .Add(EntityAttributes.AttackDamage, 6.0)
            .Add(EntityAttributes.MovementSpeed, 0.5).Build();
        Suppliers[EntityTypes.ELDER_GUARDIAN] = CreateMonsterAttributes()
            .Add(EntityAttributes.MaxHealth, 80.0)
            .Add(EntityAttributes.AttackDamage, 8.0)
            .Add(EntityAttributes.MovementSpeed, 0.3).Build();
        Suppliers[EntityTypes.ENDERMAN] = CreateMonsterAttributes()
            .Add(EntityAttributes.MaxHealth, 40.0)
            .Add(EntityAttributes.MovementSpeed, 0.3)
            .Add(EntityAttributes.AttackDamage, 7.0)
            .Add(EntityAttributes.FollowRange, 64.0)
            .Add(EntityAttributes.StepHeight, 1.0).Build();
        Suppliers[EntityTypes.GHAST] = CreateMobAttributes()
            .Add(EntityAttributes.MaxHealth, 10.0)
            .Add(EntityAttributes.FollowRange, 100.0)
            .Add(EntityAttributes.CameraDistance, 8.0)
            .Add(EntityAttributes.FlyingSpeed, 0.06).Build();
        Suppliers[EntityTypes.GIANT] = CreateMonsterAttributes()
            .Add(EntityAttributes.MaxHealth, 100.0)
            .Add(EntityAttributes.MovementSpeed, 0.5)
            .Add(EntityAttributes.AttackDamage, 50.0)
            .Add(EntityAttributes.CameraDistance, 16.0).Build();
        Suppliers[EntityTypes.PHANTOM] = CreateMobAttributes()
            .Add(EntityAttributes.MaxHealth, 20.0)
            .Add(EntityAttributes.AttackDamage, 6.0)
            .Add(EntityAttributes.FollowRange, 64.0).Build();
        Suppliers[EntityTypes.RAVAGER] = CreateMonsterAttributes()
            .Add(EntityAttributes.MaxHealth, 100.0)
            .Add(EntityAttributes.MovementSpeed, 0.3)
            .Add(EntityAttributes.KnockbackResistance, 0.75)
            .Add(EntityAttributes.AttackDamage, 12.0)
            .Add(EntityAttributes.AttackKnockback, 1.5)
            .Add(EntityAttributes.FollowRange, 32.0)
            .Add(EntityAttributes.StepHeight, 1.0).Build();
        Suppliers[EntityTypes.SHULKER] = CreateMobAttributes()
            .Add(EntityAttributes.MaxHealth, 30.0).Build();
        Suppliers[EntityTypes.STRIDER] = CreateAnimalAttributes()
            .Add(EntityAttributes.MaxHealth, 20.0)
            .Add(EntityAttributes.MovementSpeed, 0.175).Build();
        Suppliers[EntityTypes.VEX] = CreateMonsterAttributes()
            .Add(EntityAttributes.MaxHealth, 14.0)
            .Add(EntityAttributes.AttackDamage, 4.0).Build();
        Suppliers[EntityTypes.EVOKER] = CreateMonsterAttributes()
            .Add(EntityAttributes.MaxHealth, 24.0)
            .Add(EntityAttributes.MovementSpeed, 0.5)
            .Add(EntityAttributes.FollowRange, 12.0).Build();
        Suppliers[EntityTypes.ILLUSIONER] = CreateMonsterAttributes()
            .Add(EntityAttributes.MaxHealth, 32.0)
            .Add(EntityAttributes.MovementSpeed, 0.5)
            .Add(EntityAttributes.FollowRange, 18.0).Build();
        Suppliers[EntityTypes.PILLAGER] = CreateMonsterAttributes()
            .Add(EntityAttributes.MaxHealth, 24.0)
            .Add(EntityAttributes.MovementSpeed, 0.35)
            .Add(EntityAttributes.FollowRange, 32.0)
            .Add(EntityAttributes.AttackDamage, 5.0).Build();
        Suppliers[EntityTypes.VINDICATOR] = CreateMonsterAttributes()
            .Add(EntityAttributes.MaxHealth, 24.0)
            .Add(EntityAttributes.MovementSpeed, 0.35)
            .Add(EntityAttributes.FollowRange, 12.0)
            .Add(EntityAttributes.AttackDamage, 5.0).Build();
        Suppliers[EntityTypes.WITCH] = CreateMonsterAttributes()
            .Add(EntityAttributes.MaxHealth, 26.0)
            .Add(EntityAttributes.MovementSpeed, 0.25).Build();
        Suppliers[EntityTypes.ZOGLIN] = CreateMonsterAttributes()
            .Add(EntityAttributes.MaxHealth, 40.0)
            .Add(EntityAttributes.MovementSpeed, 0.3)
            .Add(EntityAttributes.KnockbackResistance, 0.6)
            .Add(EntityAttributes.AttackKnockback, 1.0)
            .Add(EntityAttributes.AttackDamage, 6.0).Build();
        Suppliers[EntityTypes.COD] = CreateMobAttributes()
            .Add(EntityAttributes.MaxHealth, 3.0).Build();
        Suppliers[EntityTypes.SALMON] = CreateMobAttributes()
            .Add(EntityAttributes.MaxHealth, 3.0).Build();
        Suppliers[EntityTypes.PUFFERFISH] = CreateMobAttributes()
            .Add(EntityAttributes.MaxHealth, 3.0).Build();
        Suppliers[EntityTypes.TROPICAL_FISH] = CreateMobAttributes()
            .Add(EntityAttributes.MaxHealth, 3.0).Build();
        Suppliers[EntityTypes.TADPOLE] = CreateAnimalAttributes()
            .Add(EntityAttributes.MaxHealth, 6.0)
            .Add(EntityAttributes.MovementSpeed, 1.0).Build();
        Suppliers[EntityTypes.AXOLOTL] = CreateAnimalAttributes()
            .Add(EntityAttributes.MaxHealth, 14.0)
            .Add(EntityAttributes.MovementSpeed, 1.0)
            .Add(EntityAttributes.AttackDamage, 2.0)
            .Add(EntityAttributes.StepHeight, 1.0).Build();
        Suppliers[EntityTypes.FROG] = CreateAnimalAttributes()
            .Add(EntityAttributes.MaxHealth, 10.0)
            .Add(EntityAttributes.MovementSpeed, 1.0)
            .Add(EntityAttributes.AttackDamage, 10.0)
            .Add(EntityAttributes.StepHeight, 1.0).Build();
        Suppliers[EntityTypes.SULFUR_CUBE] = CreateMobAttributes()
            .Add(EntityAttributes.TemptRange, 8.0).Build();
        Suppliers[EntityTypes.SLIME] = CreateMonsterAttributes().Build();
        Suppliers[EntityTypes.MAGMA_CUBE] = CreateMonsterAttributes()
            .Add(EntityAttributes.MovementSpeed, 0.2).Build();
        Suppliers[EntityTypes.BREEZE] = CreateMonsterAttributes()
            .Add(EntityAttributes.MovementSpeed, 0.63)
            .Add(EntityAttributes.MaxHealth, 30.0)
            .Add(EntityAttributes.FollowRange, 24.0)
            .Add(EntityAttributes.AttackDamage, 3.0).Build();
        Suppliers[EntityTypes.PLAYER] = CreatePlayerAttributes().Build();
        Suppliers[EntityTypes.ARMOR_STAND] = CreateLivingAttributes()
            .Add(EntityAttributes.StepHeight, 0.0).Build();
        Suppliers[EntityTypes.MANNEQUIN] = CreateLivingAttributes().Build();
    }

    //CreateLivingAttributes living base table, maps to vanilla LivingEntity.createLivingAttributes
    private static AttributeSupplier.Builder CreateLivingAttributes()
        => AttributeSupplier.Builder.Create()
            .Add(EntityAttributes.MaxHealth)
            .Add(EntityAttributes.KnockbackResistance)
            .Add(EntityAttributes.MovementSpeed)
            .Add(EntityAttributes.Armor)
            .Add(EntityAttributes.ArmorToughness)
            .Add(EntityAttributes.MaxAbsorption)
            .Add(EntityAttributes.StepHeight)
            .Add(EntityAttributes.Scale)
            .Add(EntityAttributes.Gravity)
            .Add(EntityAttributes.SafeFallDistance)
            .Add(EntityAttributes.FallDamageMultiplier)
            .Add(EntityAttributes.JumpStrength)
            .Add(EntityAttributes.EntityInteractionRange)
            .Add(EntityAttributes.OxygenBonus)
            .Add(EntityAttributes.BurningTime)
            .Add(EntityAttributes.ExplosionKnockbackResistance)
            .Add(EntityAttributes.WaterMovementEfficiency)
            .Add(EntityAttributes.MovementEfficiency)
            .Add(EntityAttributes.AttackKnockback)
            .Add(EntityAttributes.CameraDistance)
            .Add(EntityAttributes.WaypointTransmitRange)
            .Add(EntityAttributes.Bounciness)
            .Add(EntityAttributes.AirDragModifier)
            .Add(EntityAttributes.FrictionModifier)
            .Add(EntityAttributes.NameTagDistance)
            .Add(EntityAttributes.BelowNameDistance);

    //CreateMobAttributes mob table, the living base plus follow range 16, maps to vanilla Mob.createMobAttributes
    private static AttributeSupplier.Builder CreateMobAttributes()
        => CreateLivingAttributes().Add(EntityAttributes.FollowRange, 16.0);

    //CreateAnimalAttributes animal table, the mob table plus temptation range 10, maps to vanilla Animal.createAnimalAttributes
    private static AttributeSupplier.Builder CreateAnimalAttributes()
        => CreateMobAttributes().Add(EntityAttributes.TemptRange, 10.0);

    //CreateMonsterAttributes monster table, the mob table plus attack damage, maps to vanilla Monster.createMonsterAttributes
    private static AttributeSupplier.Builder CreateMonsterAttributes()
        => CreateMobAttributes().Add(EntityAttributes.AttackDamage);

    //CreatePlayerAttributes player table, maps to vanilla Player.createAttributes
    private static AttributeSupplier.Builder CreatePlayerAttributes()
        => CreateLivingAttributes()
            .Add(EntityAttributes.AttackDamage, 1.0)
            .Add(EntityAttributes.MovementSpeed, 0.1)
            .Add(EntityAttributes.AttackSpeed, EntityAttributes.DefaultAttackSpeed)
            .Add(EntityAttributes.Luck)
            .Add(EntityAttributes.BlockInteractionRange)
            .Add(EntityAttributes.BlockBreakSpeed)
            .Add(EntityAttributes.SubmergedMiningSpeed)
            .Add(EntityAttributes.SneakingSpeed)
            .Add(EntityAttributes.MiningEfficiency)
            .Add(EntityAttributes.SweepingDamageRatio)
            .Add(EntityAttributes.WaypointTransmitRange, 6.0E7)
            .Add(EntityAttributes.WaypointReceiveRange, 6.0E7);
}
