namespace NacreCraft.DataFixer.Schemas;

using System;
using System.Collections.Generic;
using System.Reflection;
using NacreCraft.DataFixer.Fixes;
using NacreCraft.DataFixer.Types.Templates;

//V1Foundation maps to the vanilla V99 base Schema
//registers the recursive types needed when constructing the V1_21 segment Schema: ENTITY_TREE/ITEM_STACK/BLOCK_ENTITY/ENTITY etc.
//simplifies V99.registerTypes: only registers types actually referenced by the V1_21 segment; others use Remainder placeholders
//registers ENTITY/BLOCK_ENTITY as TaggedChoice so NamedEntityFix.GetChoiceType can find the child types
public class V1Foundation : Schema
{
    public V1Foundation(int versionKey, Schema? parent) : base(versionKey, parent) { }

    public override void RegisterTypes(Schema schema, Dictionary<string, Func<TypeTemplate>> entityTypes, Dictionary<string, Func<TypeTemplate>> blockEntityTypes)
    {
        base.RegisterTypes(schema, entityTypes, blockEntityTypes);

        //recursive type: registers ENTITY as a simplified TaggedChoice("id",NamespacedString,entityTypes)
        //omits the vanilla ENTITY_EQUIPMENT+custom_name to simplify the end-to-end test path
        schema.RegisterType(true, References.Entity, () => DSL.TaggedChoice("id", NamespacedSchema.NamespacedString(), BuildTemplateMap(entityTypes)));

        //registers BLOCK_ENTITY as a simplified TaggedChoice("id",NamespacedString,blockEntityTypes)
        //omits the vanilla components field to simplify
        schema.RegisterType(true, References.BlockEntity, () => DSL.TaggedChoice("id", NamespacedSchema.NamespacedString(), BuildTemplateMap(blockEntityTypes)));

        //ITEM_STACK passes through as Remainder so Update/Get/Set/RenameField operate directly on CompoundTag
        schema.RegisterType(true, References.ItemStack, () => DSL.Remainder());

        //DATA_COMPONENTS passes through as Remainder
        schema.RegisterType(true, References.DataComponents, () => DSL.Remainder());

        //ENTITY_TREE/ENTITY_EQUIPMENT/PLAYER use Remainder placeholders
        schema.RegisterType(true, References.EntityTree, () => DSL.Remainder());
        schema.RegisterType(true, References.EntityEquipment, () => DSL.Remainder());
        schema.RegisterType(false, References.Player, () => DSL.Remainder());

        //non-recursive base types are registered as ConstType placeholders
        schema.RegisterType(false, References.EntityName, () => DSL.ConstType(NamespacedSchema.NamespacedString()));
        schema.RegisterType(false, References.BlockName, () => DSL.ConstType(NamespacedSchema.NamespacedString()));
        schema.RegisterType(false, References.ItemName, () => DSL.ConstType(NamespacedSchema.NamespacedString()));
        schema.RegisterType(false, References.TextComponent, () => DSL.ConstType(DSL.String()));
        schema.RegisterType(false, References.BlockState, () => DSL.Remainder());
        //placeholder container types used by the broader datafix fix set; simplified as passthrough remainders
        foreach (var typeRef in new[]
        {
            References.Level, References.LightweightLevel, References.Chunk, References.Hotbar, References.Options,
            References.Structure, References.DebugProfile, References.VillagerTrade, References.Advancements,
            References.Particle, References.SavedDataCommandStorage, References.SavedDataCustomBossEvents,
            References.SavedDataEnderDragonFight, References.SavedDataGameRules, References.SavedDataTickets,
            References.SavedDataMapData, References.SavedDataMapIndex, References.SavedDataRaids,
            References.SavedDataRandomSequences, References.SavedDataScheduledEvents, References.SavedDataScoreboard,
            References.SavedDataStopwatches, References.SavedDataStructureFeatureIndices, References.SavedDataWanderingTrader,
            References.SavedDataWeather, References.SavedDataWorldBorder, References.SavedDataWorldClocks,
            References.SavedDataWorldGenSettings, References.Biome, References.WorldGenSettings,
            References.FlatBlockState,
        })
            schema.RegisterType(false, typeRef, () => DSL.Remainder());

        //Register any remaining reference type used by later datafix classes as a remainder placeholder
        var explicitNames = new HashSet<string>
        {
            References.Entity.TypeName(), References.BlockEntity.TypeName(), References.ItemStack.TypeName(),
            References.DataComponents.TypeName(), References.EntityTree.TypeName(), References.EntityEquipment.TypeName(),
            References.Player.TypeName(), References.EntityName.TypeName(), References.BlockName.TypeName(),
            References.ItemName.TypeName(), References.TextComponent.TypeName(), References.BlockState.TypeName(),
            References.Recipe.TypeName(), References.Level.TypeName(), References.LightweightLevel.TypeName(),
            References.Chunk.TypeName(), References.Hotbar.TypeName(), References.Options.TypeName(),
            References.Structure.TypeName(), References.DebugProfile.TypeName(), References.VillagerTrade.TypeName(),
            References.Advancements.TypeName(), References.Particle.TypeName(), References.SavedDataCommandStorage.TypeName(),
            References.SavedDataCustomBossEvents.TypeName(), References.SavedDataEnderDragonFight.TypeName(),
            References.SavedDataGameRules.TypeName(), References.SavedDataTickets.TypeName(),
            References.SavedDataMapData.TypeName(), References.SavedDataMapIndex.TypeName(),
            References.SavedDataRaids.TypeName(), References.SavedDataRandomSequences.TypeName(),
            References.SavedDataScheduledEvents.TypeName(), References.SavedDataScoreboard.TypeName(),
            References.SavedDataStopwatches.TypeName(), References.SavedDataStructureFeatureIndices.TypeName(),
            References.SavedDataWanderingTrader.TypeName(), References.SavedDataWeather.TypeName(),
            References.SavedDataWorldBorder.TypeName(), References.SavedDataWorldClocks.TypeName(),
            References.SavedDataWorldGenSettings.TypeName(), References.Biome.TypeName(),
            References.WorldGenSettings.TypeName(), References.FlatBlockState.TypeName(),
        };
        foreach (var field in typeof(References).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            if (field.GetValue(null) is not DSL.ITypeReference typeRef) continue;
            if (explicitNames.Contains(typeRef.TypeName())) continue;
            schema.RegisterType(false, typeRef, () => DSL.Remainder());
        }
    }

    //buildTemplateMap invokes every Func<TypeTemplate> in the dictionary into a TypeTemplate dictionary for DSL.TaggedChoice
    private static Dictionary<string, TypeTemplate> BuildTemplateMap(Dictionary<string, Func<TypeTemplate>> source)
    {
        var result = new Dictionary<string, TypeTemplate>();
        foreach (var kv in source)
        {
            result[kv.Key] = kv.Value();
        }
        return result;
    }

    //registerEntities returns placeholder templates for all entity names referenced by the 21 Fix classes in the V1_21 segment
    //MemoryExpiryDataFix uses villager; FixProjectileStoredItem/ProjectileStoredWeaponFix use trident/arrow/spectral_arrow
    //SaddleEquipmentSlotFix uses horse/skeleton_horse/zombie_horse/donkey/mule/camel/llama/trader_llama/pig/strider
    public override Dictionary<string, Func<TypeTemplate>> RegisterEntities(Schema schema)
    {
        var map = new Dictionary<string, Func<TypeTemplate>>();
        schema.RegisterSimple(map, "minecraft:villager");
        schema.RegisterSimple(map, "minecraft:piglin");
        schema.RegisterSimple(map, "minecraft:trident");
        schema.RegisterSimple(map, "minecraft:arrow");
        schema.RegisterSimple(map, "minecraft:spectral_arrow");
        schema.RegisterSimple(map, "minecraft:horse");
        schema.RegisterSimple(map, "minecraft:skeleton_horse");
        schema.RegisterSimple(map, "minecraft:zombie_horse");
        schema.RegisterSimple(map, "minecraft:donkey");
        schema.RegisterSimple(map, "minecraft:mule");
        schema.RegisterSimple(map, "minecraft:camel");
        schema.RegisterSimple(map, "minecraft:llama");
        schema.RegisterSimple(map, "minecraft:trader_llama");
        schema.RegisterSimple(map, "minecraft:pig");
        schema.RegisterSimple(map, "minecraft:strider");
        //placeholder entities referenced by the datafix fixes for mob effects, banners, block positions and potion splitting
        foreach (var entityName in new[]
        {
            "minecraft:area_effect_cloud", "minecraft:copper_golem", "minecraft:wolf", "minecraft:mooshroom",
            "minecraft:potion", "minecraft:bee", "minecraft:end_crystal", "minecraft:wandering_trader",
            "minecraft:witch", "minecraft:ravager", "minecraft:pillager", "minecraft:illusioner",
            "minecraft:evoker", "minecraft:vindicator", "minecraft:falling_block", "minecraft:vex",
            "minecraft:phantom", "minecraft:turtle", "minecraft:item_frame", "minecraft:glow_item_frame",
            "minecraft:painting", "minecraft:leash_knot", "minecraft:tnt", "minecraft:zombie_villager",
            "minecraft:armadillo", "minecraft:breeze", "minecraft:bogged", "minecraft:creaking",
            "minecraft:happy_ghast", "minecraft:pale_oak_boat", "minecraft:pale_oak_chest_boat",
            "minecraft:mannequin", "minecraft:nautilus", "minecraft:zombie_nautilus",
            "minecraft:parched", "minecraft:camel_husk", "minecraft:sulfur_cube",
        })
            schema.RegisterSimple(map, entityName);
        return map;
    }

    //registerBlockEntities returns placeholder templates for all block entity names referenced by the V1_21 segment Fix classes
    //JukeboxTicksSinceSongStartedFix uses jukebox; TrialSpawnerConfigFix/TrialSpawnerConfigInRegistryFix use trial_spawner
    //DecoratedPotFieldRenameFix uses decorated_pot
    public override Dictionary<string, Func<TypeTemplate>> RegisterBlockEntities(Schema schema)
    {
        var map = new Dictionary<string, Func<TypeTemplate>>();
        schema.RegisterSimple(map, "minecraft:jukebox");
        schema.RegisterSimple(map, "minecraft:trial_spawner");
        schema.RegisterSimple(map, "minecraft:decorated_pot");
        //placeholder block entities referenced by the datafix fixes for banners, signs, beehives, locks and mob effects
        foreach (var blockEntityName in new[]
        {
            "minecraft:banner", "minecraft:skull", "minecraft:beehive", "minecraft:brushable_block",
            "minecraft:beacon", "minecraft:furnace", "minecraft:blast_furnace", "minecraft:smoker",
            "minecraft:sign", "minecraft:hanging_sign", "minecraft:end_gateway", "minecraft:crafter",
            "minecraft:vault", "minecraft:creaking_heart", "minecraft:test_block",
            "minecraft:test_instance_block", "minecraft:shelf", "minecraft:copper_golem_statue",
            "minecraft:potent_sulfur", "minecraft:bed",
        })
            schema.RegisterSimple(map, blockEntityName);
        return map;
    }
}
