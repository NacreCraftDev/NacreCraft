using NacreCraft.Codec;
using NacreCraft.DataFixer.Util;
using NacreCraft.Game.World.Food;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Items.Equipment;
using NacreCraft.Game.World.Maps;
using NacreCraft.Game.World.Items.Component.Predicates;
using NacreCraft.Network;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Registry;
using NacreCraft.Game.World.Entity.Animal.Fish;
using NacreCraft.Game.World.Entity.Animal.Axolotl;
using NacreCraft.Game.World.Entity.Animal.Cow;
using ChatComponent = NacreCraft.Network.Chat.Component;
using RegistryChickenVariant = NacreCraft.Registry.ChickenVariant;

namespace NacreCraft.Game.World.Items;

//DataComponents predefined component types, maps to vanilla net.minecraft.core.component.DataComponents
//Simplified: only simple value components are implemented, using object boxing to match the Java Integer/Boolean/Unit boxing semantics
//The persistence codec is used by the command-layer item component syntax; non-persistent components pass null like vanilla to stay transient
//Complex business-type components (FoodProperties/Tool/Weapon/Enchantments/ItemLore etc.) are completed once the business subsystems are ready
//Bootstrap is called by ClientMain/ServerMain after NacreCraftKernel.Initialize
public static class DataComponents
{
    //MAX_STACK_SIZE item max stack size
    public static readonly DataComponentType<object> MAX_STACK_SIZE = Register(
        "max_stack_size", IntObjectNbtCodec.Instance, new VarIntObjectCodec());

    //MAX_DAMAGE item max durability
    public static readonly DataComponentType<object> MAX_DAMAGE = Register(
        "max_damage", IntObjectNbtCodec.Instance, new VarIntObjectCodec());

    //DAMAGE item current damage
    public static readonly DataComponentType<object> DAMAGE = Register(
        "damage", IntObjectNbtCodec.Instance, new VarIntObjectCodec());

    //REPAIR_COST repair cost
    public static readonly DataComponentType<object> REPAIR_COST = Register(
        "repair_cost", IntObjectNbtCodec.Instance, new VarIntObjectCodec());

    //UNBREAKABLE unbreakable flag
    public static readonly DataComponentType<object> UNBREAKABLE = Register(
        "unbreakable", UnitObjectNbtCodec.Instance, new UnitObjectCodec());

    //CREATIVE_SLOT_LOCK creative slot lock; vanilla has no persistence codec so it stays transient
    public static readonly DataComponentType<object> CREATIVE_SLOT_LOCK = Register(
        "creative_slot_lock", null, new UnitObjectCodec());

    //INTANGIBLE_PROJECTILE intangible projectile
    public static readonly DataComponentType<object> INTANGIBLE_PROJECTILE = Register(
        "intangible_projectile", UnitObjectNbtCodec.Instance, new UnitObjectCodec());

    //ENCHANTMENT_GLINT_OVERRIDE enchantment glint override
    public static readonly DataComponentType<object> ENCHANTMENT_GLINT_OVERRIDE = Register(
        "enchantment_glint_override", BooleanObjectNbtCodec.Instance, new BooleanObjectCodec());

    //BEES bees stored in a bee nest
    public static readonly DataComponentType<object> BEES = Register(
        "bees", new ObjectCodec<Bees>(Bees.Codec), new ObjectStreamCodec<Bees>(Bees.StreamCodec));

    //BUNDLE_CONTENTS bundle contents
    public static readonly DataComponentType<object> BUNDLE_CONTENTS = Register(
        "bundle_contents", new ObjectCodec<BundleContents>(BundleContents.PersistentCodec), new ObjectStreamCodec<BundleContents>(BundleContents.StreamCodec));

    //BLOCK_ENTITY_DATA block entity data carried by a block item, flushed into the new block entity when the block is placed
    public static readonly DataComponentType<object> BLOCK_ENTITY_DATA = Register(
        "block_entity_data",
        new ObjectCodec<TypedEntityData<Holder<BlockEntityType<object>>>>(
            TypedEntityData<Holder<BlockEntityType<object>>>.CodecOf(HolderSetCodecs.BlockEntityTypeRef)),
        new ObjectStreamCodec<TypedEntityData<Holder<BlockEntityType<object>>>>(
            TypedEntityData<Holder<BlockEntityType<object>>>.StreamCodecOf(
                ByteBufCodecs.Holder(Registries.BLOCK_ENTITY_TYPE))));

    //CUSTOM_DATA free-form custom data; item NBT predicates use it to match contents
    public static readonly DataComponentType<object> CUSTOM_DATA = Register(
        "custom_data",
        new ObjectCodec<CustomData>(CustomData.PersistentCodec),
        new ObjectStreamCodec<CustomData>(CustomData.StreamCodec));

    //FIREWORK_EXPLOSION firework explosion effect
    public static readonly DataComponentType<object> FIREWORK_EXPLOSION = Register(
        "firework_explosion",
        new ObjectCodec<FireworkExplosion>(FireworkExplosion.Codec),
        new ObjectStreamCodec<FireworkExplosion>(FireworkExplosion.StreamCodec));

    //FIREWORKS firework rocket data
    public static readonly DataComponentType<object> FIREWORKS = Register(
        "fireworks",
        new ObjectCodec<Fireworks>(Fireworks.Codec),
        new ObjectStreamCodec<Fireworks>(Fireworks.StreamCodec));

    //POTION_CONTENTS potion contents
    public static readonly DataComponentType<object> POTION_CONTENTS = Register(
        "potion_contents",
        new ObjectCodec<PotionContents>(PotionContents.Codec),
        new ObjectStreamCodec<PotionContents>(PotionContents.StreamCodec));

    //POTION_DURATION_SCALE duration multiplier for potion effects, maps to vanilla potion_duration_scale
    public static readonly DataComponentType<object> POTION_DURATION_SCALE = Register(
        "potion_duration_scale", FloatObjectNbtCodec.Instance, new FloatObjectCodec());

    //SHULKER_COLOR the dye color of a shulker, maps to vanilla shulker_color
    public static readonly DataComponentType<object> SHULKER_COLOR = Register(
        "shulker_color",
        new ObjectCodec<DyeColor>(DyeColor.Codec),
        new ObjectStreamCodec<DyeColor>(DyeColor.StreamCodec));

    //CONTAINER item container contents
    public static readonly DataComponentType<object> CONTAINER = Register(
        "container",
        new ObjectCodec<ItemContainerContents>(ItemContainerContents.Codec),
        new ObjectStreamCodec<ItemContainerContents>(ItemContainerContents.StreamCodec));

    //ATTRIBUTE_MODIFIERS item attribute modifier entries
    public static readonly DataComponentType<object> ATTRIBUTE_MODIFIERS = Register(
        "attribute_modifiers",
        new ObjectCodec<ItemAttributeModifiers>(ItemAttributeModifiers.Codec),
        new ObjectStreamCodec<ItemAttributeModifiers>(ItemAttributeModifiers.StreamCodec));

    //ENCHANTMENTS item enchantment map
    public static readonly DataComponentType<object> ENCHANTMENTS = Register(
        "enchantments",
        new ObjectCodec<ItemEnchantments>(ItemEnchantments.Codec),
        new ObjectStreamCodec<ItemEnchantments>(ItemEnchantments.StreamCodec));

    //ENCHANTABLE item enchantability value, maps to vanilla enchantable
    public static readonly DataComponentType<object> ENCHANTABLE = Register(
        "enchantable",
        new ObjectCodec<NacreCraft.Game.World.Items.Enchanting.Enchantable>(
            NacreCraft.Game.World.Items.Enchanting.Enchantable.Codec),
        new ObjectStreamCodec<NacreCraft.Game.World.Items.Enchanting.Enchantable>(
            NacreCraft.Game.World.Items.Enchanting.Enchantable.StreamCodec));

    //ADDITIONAL_TRADE_COST transient extra emerald cost applied by trade item modifiers, maps to vanilla additional_trade_cost
    public static readonly DataComponentType<object> ADDITIONAL_TRADE_COST = Register(
        "additional_trade_cost", null, new VarIntObjectCodec());

    //STORED_ENCHANTMENTS enchantment map stored in an enchanted book
    public static readonly DataComponentType<object> STORED_ENCHANTMENTS = Register(
        "stored_enchantments",
        new ObjectCodec<ItemEnchantments>(ItemEnchantments.Codec),
        new ObjectStreamCodec<ItemEnchantments>(ItemEnchantments.StreamCodec));

    //TRIM armor trim
    public static readonly DataComponentType<object> TRIM = Register(
        "trim",
        new ObjectCodec<ArmorTrim>(ArmorTrim.Codec),
        new ObjectStreamCodec<ArmorTrim>(ArmorTrim.StreamCodec));

    //JUKEBOX_PLAYABLE jukebox playable track
    public static readonly DataComponentType<object> JUKEBOX_PLAYABLE = Register(
        "jukebox_playable",
        new ObjectCodec<JukeboxPlayable>(JukeboxPlayable.Codec),
        new ObjectStreamCodec<JukeboxPlayable>(JukeboxPlayable.StreamCodec));

    //WRITABLE_BOOK_CONTENT book and quill contents
    public static readonly DataComponentType<object> WRITABLE_BOOK_CONTENT = Register(
        "writable_book_content",
        new ObjectCodec<WritableBookContent>(WritableBookContent.Codec),
        new ObjectStreamCodec<WritableBookContent>(WritableBookContent.StreamCodec));

    //WRITTEN_BOOK_CONTENT written book contents
    public static readonly DataComponentType<object> WRITTEN_BOOK_CONTENT = Register(
        "written_book_content",
        new ObjectCodec<WrittenBookContent>(WrittenBookContent.Codec),
        new ObjectStreamCodec<WrittenBookContent>(WrittenBookContent.StreamCodec));

    //VILLAGER_VARIANT villager variant, the value is a reference into the villager type registry
    public static readonly DataComponentType<object> VILLAGER_VARIANT = Register(
        "villager_variant",
        new ObjectCodec<Holder<VillagerType>>(HolderSetCodecs.VillagerTypeRef),
        new ObjectStreamCodec<Holder<VillagerType>>(ByteBufCodecs.Holder(Registries.VILLAGER_TYPE)));

    //FOOD food component: nutrition, saturation and whether the item can always be eaten
    public static readonly DataComponentType<object> FOOD = Register(
        "food",
        new ObjectCodec<FoodProperties>(FoodProperties.Codec),
        new ObjectStreamCodec<FoodProperties>(FoodProperties.StreamCodec));

    //USE_COOLDOWN item cooldown after use: seconds plus optional cooldown group
    public static readonly DataComponentType<object> USE_COOLDOWN = Register(
        "use_cooldown",
        new ObjectCodec<UseCooldown>(UseCooldown.Codec),
        new ObjectStreamCodec<UseCooldown>(UseCooldown.StreamCodec));

    //INSTRUMENT the instrument a goat horn plays
    public static readonly DataComponentType<object> INSTRUMENT = Register(
        "instrument",
        new ObjectCodec<InstrumentComponent>(InstrumentComponent.Codec),
        new ObjectStreamCodec<InstrumentComponent>(InstrumentComponent.StreamCodec));

    //EQUIPPABLE equippable component: target slot, sounds, asset and behavior flags
    public static readonly DataComponentType<object> EQUIPPABLE = Register(
        "equippable",
        new ObjectCodec<Equippable>(Equippable.Codec),
        new ObjectStreamCodec<Equippable>(Equippable.StreamCodec));

    //ITEM_NAME the default display name component, maps to vanilla item_name
    public static readonly DataComponentType<object> ITEM_NAME = Register(
        "item_name",
        new ObjectCodec<ChatComponent>(NacreCraft.Network.Chat.ComponentSerialization.Codec),
        new ObjectStreamCodec<ChatComponent>(NacreCraft.Network.Chat.ComponentSerialization.StreamCodec));

    //CUSTOM_NAME the anvil-given display name, maps to vanilla custom_name
    public static readonly DataComponentType<object> CUSTOM_NAME = Register(
        "custom_name",
        new ObjectCodec<ChatComponent>(NacreCraft.Network.Chat.ComponentSerialization.Codec),
        new ObjectStreamCodec<ChatComponent>(NacreCraft.Network.Chat.ComponentSerialization.StreamCodec));

    //LORE the item lore lines, maps to vanilla lore
    public static readonly DataComponentType<object> LORE = Register(
        "lore",
        new ObjectCodec<ItemLore>(ItemLore.Codec),
        new ObjectStreamCodec<ItemLore>(ItemLore.StreamCodec));

    //RARITY the item rarity, maps to vanilla rarity
    public static readonly DataComponentType<object> RARITY = Register(
        "rarity",
        new ObjectCodec<Rarity>(RarityExtensions.Codec),
        new ObjectStreamCodec<Rarity>(RarityExtensions.StreamCodec));

    //LODESTONE_TRACKER the lodestone target of a compass, maps to vanilla lodestone_tracker
    public static readonly DataComponentType<object> LODESTONE_TRACKER = Register(
        "lodestone_tracker",
        new ObjectCodec<LodestoneTracker>(LodestoneTracker.Codec),
        new ObjectStreamCodec<LodestoneTracker>(LodestoneTracker.StreamCodec));

    //BASE_COLOR the base dye color of a shield, maps to vanilla base_color
    public static readonly DataComponentType<object> BASE_COLOR = Register(
        "base_color",
        new ObjectCodec<DyeColor>(DyeColor.Codec),
        new ObjectStreamCodec<DyeColor>(DyeColor.StreamCodec));

    //DYED_COLOR the leather dye color, maps to vanilla dyed_color
    public static readonly DataComponentType<object> DYED_COLOR = Register(
        "dyed_color",
        new ObjectCodec<DyedItemColor>(DyedItemColor.Codec),
        new ObjectStreamCodec<DyedItemColor>(DyedItemColor.StreamCodec));

    //MAP_COLOR the RGB tint of a filled map, maps to vanilla map_color
    public static readonly DataComponentType<object> MAP_COLOR = Register(
        "map_color",
        new ObjectCodec<MapItemColor>(MapItemColor.Codec),
        new ObjectStreamCodec<MapItemColor>(MapItemColor.StreamCodec));

    //MAP_ID the saved map id, maps to vanilla map_id
    public static readonly DataComponentType<object> MAP_ID = Register(
        "map_id",
        new ObjectCodec<MapId>(MapId.Codec),
        new ObjectStreamCodec<MapId>(MapId.StreamCodec));

    //MAP_DECORATIONS the decorative markers embedded on a filled map, maps to vanilla map_decorations
    public static readonly DataComponentType<object> MAP_DECORATIONS = Register(
        "map_decorations",
        new ObjectCodec<MapDecorations>(MapDecorations.Codec),
        new ObjectStreamCodec<MapDecorations>(MapDecorations.StreamCodec));

    //MAP_POST_PROCESSING the map post-processing mode, maps to vanilla map_post_processing
    public static readonly DataComponentType<object> MAP_POST_PROCESSING = Register(
        "map_post_processing",
        new ObjectCodec<MapPostProcessing>(MapPostProcessingExtensions.Codec),
        new ObjectStreamCodec<MapPostProcessing>(MapPostProcessingExtensions.StreamCodec));

    //CONSUMABLE the consumable behavior, maps to vanilla consumable
    public static readonly DataComponentType<object> CONSUMABLE = Register(
        "consumable",
        new ObjectCodec<Consumable>(Consumable.Codec),
        new ObjectStreamCodec<Consumable>(Consumable.StreamCodec));

    //OMINOUS_BOTTLE_AMPLIFIER the bad omen amplifier granted by an ominous bottle, maps to vanilla ominous_bottle_amplifier
    public static readonly DataComponentType<object> OMINOUS_BOTTLE_AMPLIFIER = Register(
        "ominous_bottle_amplifier",
        new ObjectCodec<OminousBottleAmplifier>(OminousBottleAmplifier.Codec),
        new ObjectStreamCodec<OminousBottleAmplifier>(OminousBottleAmplifier.StreamCodec));

    //RECIPES recipe ids granted by a knowledge book, maps to vanilla recipes
    public static readonly DataComponentType<object> RECIPES = Register(
        "recipes",
        ItemComponentCodecs.IdentifierCodec.ListOf().Xmap(recipes => (object)recipes, value => (IReadOnlyList<Identifier>)value),
        new IdentifierListObjectStreamCodec());

    //CHARGED_PROJECTILES projectiles loaded into a crossbow, maps to vanilla charged_projectiles
    public static readonly DataComponentType<object> CHARGED_PROJECTILES = Register(
        "charged_projectiles",
        new ObjectCodec<ChargedProjectiles>(ChargedProjectiles.Codec),
        new ObjectStreamCodec<ChargedProjectiles>(ChargedProjectiles.StreamCodec));

    //BUCKET_ENTITY_DATA entity data stored on a mob bucket, maps to vanilla bucket_entity_data
    public static readonly DataComponentType<object> BUCKET_ENTITY_DATA = Register(
        "bucket_entity_data",
        new ObjectCodec<CustomData>(CustomData.PersistentCodec),
        new ObjectStreamCodec<CustomData>(CustomData.StreamCodec));

    //SULFUR_CUBE_CONTENT the block item swallowed by a sulfur cube, maps to vanilla sulfur_cube_content
    public static readonly DataComponentType<object> SULFUR_CUBE_CONTENT = Register(
        "sulfur_cube_content",
        new ObjectCodec<SulfurCubeContent>(SulfurCubeContent.Codec),
        new ObjectStreamCodec<SulfurCubeContent>(SulfurCubeContent.StreamCodec));

    //SALMON_SIZE salmon size variant carried by a salmon bucket, maps to vanilla salmon/size
    public static readonly DataComponentType<object> SALMON_SIZE = Register(
        "salmon/size",
        new ObjectCodec<SalmonVariant>(FishVariantCodecs.SalmonVariantCodec),
        new ObjectStreamCodec<SalmonVariant>(FishVariantCodecs.SalmonVariantStreamCodec));

    //TROPICAL_FISH_PATTERN tropical fish pattern carried by a tropical fish bucket, maps to vanilla tropical_fish/pattern
    public static readonly DataComponentType<object> TROPICAL_FISH_PATTERN = Register(
        "tropical_fish/pattern",
        new ObjectCodec<TropicalFishPattern>(FishVariantCodecs.TropicalFishPatternCodec),
        new ObjectStreamCodec<TropicalFishPattern>(FishVariantCodecs.TropicalFishPatternStreamCodec));

    //TROPICAL_FISH_BASE_COLOR tropical fish base color carried by a tropical fish bucket, maps to vanilla tropical_fish/base_color
    public static readonly DataComponentType<object> TROPICAL_FISH_BASE_COLOR = Register(
        "tropical_fish/base_color",
        new ObjectCodec<DyeColor>(DyeColor.Codec),
        new ObjectStreamCodec<DyeColor>(DyeColor.StreamCodec));

    //TROPICAL_FISH_PATTERN_COLOR tropical fish pattern color carried by a tropical fish bucket, maps to vanilla tropical_fish/pattern_color
    public static readonly DataComponentType<object> TROPICAL_FISH_PATTERN_COLOR = Register(
        "tropical_fish/pattern_color",
        new ObjectCodec<DyeColor>(DyeColor.Codec),
        new ObjectStreamCodec<DyeColor>(DyeColor.StreamCodec));

    //AXOLOTL_VARIANT axolotl color variant carried by an axolotl bucket, maps to vanilla axolotl/variant
    public static readonly DataComponentType<object> AXOLOTL_VARIANT = Register(
        "axolotl/variant",
        new ObjectCodec<AxolotlVariant>(AxolotlVariantCodecs.Codec),
        new ObjectStreamCodec<AxolotlVariant>(AxolotlVariantCodecs.StreamCodec));

    //FROG_VARIANT frog variant component, maps to vanilla frog/variant
    public static readonly DataComponentType<object> FROG_VARIANT = Register(
        "frog/variant",
        new ObjectCodec<Holder<NacreCraft.Registry.FrogVariant>>(HolderSetCodecs.FrogVariantRef),
        new ObjectStreamCodec<Holder<NacreCraft.Registry.FrogVariant>>(ByteBufCodecs.Holder(Registries.FROG_VARIANT)));

    //CHICKEN_VARIANT chicken variant component, maps to vanilla chicken/variant
    public static readonly DataComponentType<object> CHICKEN_VARIANT = Register(
        "chicken/variant",
        new ObjectCodec<Holder<RegistryChickenVariant>>(HolderSetCodecs.ChickenVariantRef),
        new ObjectStreamCodec<Holder<RegistryChickenVariant>>(ByteBufCodecs.Holder(Registries.CHICKEN_VARIANT)));

    //MOOSHROOM_VARIANT mushroom cow variant component, maps to vanilla mooshroom/variant
    public static readonly DataComponentType<object> MOOSHROOM_VARIANT = Register(
        "mooshroom/variant",
        new ObjectCodec<MushroomCow.Variant>(MushroomCow.VariantCodec),
        new ObjectStreamCodec<MushroomCow.Variant>(MushroomCow.VariantStreamCodec));

    //SHEEP_COLOR sheep wool color component, maps to vanilla sheep/color
    public static readonly DataComponentType<object> SHEEP_COLOR = Register(
        "sheep/color",
        new ObjectCodec<DyeColor>(DyeColor.Codec),
        new ObjectStreamCodec<DyeColor>(DyeColor.StreamCodec));

    //DEBUG_STICK_STATE the property name selected per block by a debug stick, maps to vanilla debug_stick_state
    public static readonly DataComponentType<object> DEBUG_STICK_STATE = Register(
        "debug_stick_state",
        new ObjectCodec<DebugStickState>(DebugStickState.Codec),
        new ObjectStreamCodec<DebugStickState>(DebugStickState.StreamCodec));

    //WEAPON the combat stats, maps to vanilla weapon
    public static readonly DataComponentType<object> WEAPON = Register(
        "weapon",
        new ObjectCodec<Weapon>(Weapon.Codec),
        new ObjectStreamCodec<Weapon>(Weapon.StreamCodec));

    //DEATH_PROTECTION the totem death effects, maps to vanilla death_protection
    public static readonly DataComponentType<object> DEATH_PROTECTION = Register(
        "death_protection",
        new ObjectCodec<DeathProtection>(DeathProtection.Codec),
        new ObjectStreamCodec<DeathProtection>(DeathProtection.StreamCodec));

    //BLOCK_STATE block state properties carried by a block item, applied after placement, maps to vanilla block_state
    public static readonly DataComponentType<object> BLOCK_STATE = Register(
        "block_state",
        new ObjectCodec<BlockItemStateProperties>(BlockItemStateProperties.Codec),
        new ObjectStreamCodec<BlockItemStateProperties>(BlockItemStateProperties.StreamCodec));

    //SUSPICIOUS_STEW_EFFECTS the effects a suspicious stew grants, maps to vanilla suspicious_stew_effects
    public static readonly DataComponentType<object> SUSPICIOUS_STEW_EFFECTS = Register(
        "suspicious_stew_effects",
        new ObjectCodec<SuspiciousStewEffects>(SuspiciousStewEffects.Codec),
        new ObjectStreamCodec<SuspiciousStewEffects>(SuspiciousStewEffects.StreamCodec));

    //TOOLTIP_DISPLAY which components are hidden from the tooltip, maps to vanilla tooltip_display
    public static readonly DataComponentType<object> TOOLTIP_DISPLAY = Register(
        "tooltip_display",
        new ObjectCodec<TooltipDisplay>(TooltipDisplay.Codec),
        new ObjectStreamCodec<TooltipDisplay>(TooltipDisplay.StreamCodec));

    //BANNER_PATTERNS the pattern layers of a banner, maps to vanilla banner_patterns
    public static readonly DataComponentType<object> BANNER_PATTERNS = Register(
        "banner_patterns",
        new ObjectCodec<BannerPatternLayers>(BannerPatternLayers.Codec),
        new ObjectStreamCodec<BannerPatternLayers>(BannerPatternLayers.StreamCodec));

    //CONTAINER_LOOT the loot table and seed of a container, maps to vanilla container_loot
    public static readonly DataComponentType<object> CONTAINER_LOOT = Register(
        "container_loot",
        new ObjectCodec<SeededContainerLoot>(SeededContainerLoot.Codec),
        new ObjectStreamCodec<SeededContainerLoot>(SeededContainerLoot.StreamCodec));

    //LOCK the item predicate that unlocks a container, maps to vanilla lock
    public static readonly DataComponentType<object> LOCK = Register(
        "lock",
        new ObjectCodec<LockCode>(LockCode.Codec),
        new ObjectStreamCodec<LockCode>(LockCode.StreamCodec));

    //POT_DECORATIONS the four sherd decorations of a decorated pot, maps to vanilla pot_decorations
    public static readonly DataComponentType<object> POT_DECORATIONS = Register(
        "pot_decorations",
        new ObjectCodec<PotDecorations>(PotDecorations.Codec),
        new ObjectStreamCodec<PotDecorations>(PotDecorations.StreamCodec));

    //PROFILE the player profile carried by a player head, maps to vanilla profile
    public static readonly DataComponentType<object> PROFILE = Register(
        "profile",
        new ObjectCodec<ResolvableProfile>(ResolvableProfile.Codec),
        new ObjectStreamCodec<ResolvableProfile>(ResolvableProfile.StreamCodec));

    //NOTE_BLOCK_SOUND the note block sound played by a player head, maps to vanilla note_block_sound
    public static readonly DataComponentType<object> NOTE_BLOCK_SOUND = Register(
        "note_block_sound",
        new ObjectCodec<Identifier>(ItemComponentCodecs.IdentifierCodec),
        new ObjectStreamCodec<Identifier>(ItemComponentCodecs.IdentifierStreamCodec));

    //CUSTOM_MODEL_DATA the four custom model data lists, maps to vanilla custom_model_data
    public static readonly DataComponentType<object> CUSTOM_MODEL_DATA = Register(
        "custom_model_data",
        new ObjectCodec<CustomModelData>(CustomModelData.Codec),
        new ObjectStreamCodec<CustomModelData>(CustomModelData.StreamCodec));

    //Register registers a single component type into BuiltInRegistries.DATA_COMPONENT_TYPE
    private static DataComponentType<object> Register(
        string name, Codec<object>? codec, StreamCodec<RegistryFriendlyByteBuf, object> streamCodec)
    {
        var type = new SimpleDataComponentType<object>(codec, streamCodec, false);
        Registry<object>.Register(BuiltInRegistries.DATA_COMPONENT_TYPE, name, type);
        return type;
    }

    //Bootstrap registers all predefined component types, called by ClientMain/ServerMain
    //C# static fields initialize on first access to the class, so this method forces the trigger to guarantee the registration timing
    public static void Bootstrap()
    {
        _ = MAX_STACK_SIZE;
        _ = BEES;
        _ = BUNDLE_CONTENTS;
        _ = BLOCK_ENTITY_DATA;
        _ = FIREWORK_EXPLOSION;
        _ = FIREWORKS;
        _ = POTION_CONTENTS;
        _ = POTION_DURATION_SCALE;
        _ = SHULKER_COLOR;
        _ = OMINOUS_BOTTLE_AMPLIFIER;
        _ = CONTAINER;
        _ = ATTRIBUTE_MODIFIERS;
        _ = ENCHANTMENTS;
        _ = ENCHANTABLE;
        _ = STORED_ENCHANTMENTS;
        _ = TRIM;
        _ = JUKEBOX_PLAYABLE;
        _ = WRITABLE_BOOK_CONTENT;
        _ = WRITTEN_BOOK_CONTENT;
        _ = VILLAGER_VARIANT;
        _ = BLOCK_STATE;
        _ = BUCKET_ENTITY_DATA;
        _ = SULFUR_CUBE_CONTENT;
        _ = SALMON_SIZE;
        _ = TROPICAL_FISH_PATTERN;
        _ = TROPICAL_FISH_BASE_COLOR;
        _ = TROPICAL_FISH_PATTERN_COLOR;
        _ = AXOLOTL_VARIANT;
        _ = FROG_VARIANT;
        _ = CHICKEN_VARIANT;
        _ = MOOSHROOM_VARIANT;
        _ = SHEEP_COLOR;
        _ = DEBUG_STICK_STATE;
        _ = CHARGED_PROJECTILES;
        _ = RECIPES;
        _ = SUSPICIOUS_STEW_EFFECTS;
        _ = TOOLTIP_DISPLAY;
        _ = BANNER_PATTERNS;
        _ = CONTAINER_LOOT;
        _ = LOCK;
        _ = POT_DECORATIONS;
        _ = PROFILE;
        _ = NOTE_BLOCK_SOUND;
        _ = CUSTOM_MODEL_DATA;
        _ = MAP_COLOR;
        _ = MAP_ID;
        _ = MAP_DECORATIONS;
        DataComponentPredicates.Bootstrap();
    }
}

//ObjectStreamCodec adapts the stream codec of a reference type into an object version for DataComponents to register complex components
internal sealed class ObjectStreamCodec<T> : StreamCodec<RegistryFriendlyByteBuf, object>
{
    private readonly StreamCodec<RegistryFriendlyByteBuf, T> _inner;

    public ObjectStreamCodec(StreamCodec<RegistryFriendlyByteBuf, T> inner) => _inner = inner;

    public object Decode(RegistryFriendlyByteBuf buf) => _inner.Decode(buf)!;

    public void Encode(RegistryFriendlyByteBuf buf, object value) => _inner.Encode(buf, (T)value);
}

//ObjectCodec adapts the persistence codec of a reference type into an object version, paired with ObjectStreamCodec
internal sealed class ObjectCodec<T> : ScalarCodec<object>
{
    private readonly Codec<T> _inner;

    public ObjectCodec(Codec<T> inner) => _inner = inner;

    public override DataResult<object> Parse<U>(DynamicOps<U> ops, U input) => _inner.Parse(ops, input).Map(value => (object)value);

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, object value) => _inner.EncodeStart(ops, (T)value);
}

//VarIntObjectCodec StreamCodec for int boxed as object, encoding with VarInt
internal sealed class VarIntObjectCodec : StreamCodec<RegistryFriendlyByteBuf, object>
{
    public object Decode(RegistryFriendlyByteBuf buf) => buf.ReadVarInt();

    public void Encode(RegistryFriendlyByteBuf buf, object value) => buf.WriteVarInt((int)value);
}

//BooleanObjectCodec StreamCodec for bool boxed as object, reads 1 byte
internal sealed class BooleanObjectCodec : StreamCodec<RegistryFriendlyByteBuf, object>
{
    public object Decode(RegistryFriendlyByteBuf buf) => buf.ReadBoolean();

    public void Encode(RegistryFriendlyByteBuf buf, object value) => buf.WriteBoolean((bool)value);
}

//UnitObjectCodec StreamCodec for Unit boxed as object, no payload and decoding returns Unit.Instance
internal sealed class UnitObjectCodec : StreamCodec<RegistryFriendlyByteBuf, object>
{
    public object Decode(RegistryFriendlyByteBuf buf) => Unit.Instance;

    public void Encode(RegistryFriendlyByteBuf buf, object value) { }
}

//IntObjectNbtCodec persistence codec for int components, converting to and from NBT Int
internal sealed class IntObjectNbtCodec : ScalarCodec<object>
{
    public static readonly IntObjectNbtCodec Instance = new();

    public override DataResult<object> Parse<U>(DynamicOps<U> ops, U input)
        => Codecs.Int.Parse(ops, input).Map(value => (object)value);

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, object value)
        => Codecs.Int.EncodeStart(ops, (int)value);
}

//BooleanObjectNbtCodec persistence codec for bool components, converting to and from NBT Byte
internal sealed class BooleanObjectNbtCodec : ScalarCodec<object>
{
    public static readonly BooleanObjectNbtCodec Instance = new();

    public override DataResult<object> Parse<U>(DynamicOps<U> ops, U input)
        => Codecs.Bool.Parse(ops, input).Map(value => (object)value);

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, object value)
        => Codecs.Bool.EncodeStart(ops, (bool)value);
}

//FloatObjectNbtCodec persistence codec for float components, converting to and from NBT Float
internal sealed class FloatObjectNbtCodec : ScalarCodec<object>
{
    public static readonly FloatObjectNbtCodec Instance = new();

    public override DataResult<object> Parse<U>(DynamicOps<U> ops, U input)
        => Codecs.Float.Parse(ops, input).Map(value => (object)value);

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, object value)
        => Codecs.Float.EncodeStart(ops, (float)value);
}

internal sealed class FloatObjectCodec : StreamCodec<RegistryFriendlyByteBuf, object>
{
    public object Decode(RegistryFriendlyByteBuf buf) => buf.ReadFloat();

    public void Encode(RegistryFriendlyByteBuf buf, object value) => buf.WriteFloat((float)value);
}

//UnitObjectNbtCodec persistence codec for unit components, matching vanilla Unit.CODEC which always parses and encodes to empty
internal sealed class UnitObjectNbtCodec : ScalarCodec<object>
{
    public static readonly UnitObjectNbtCodec Instance = new();

    public override DataResult<object> Parse<U>(DynamicOps<U> ops, U input)
        => DataResult<object>.Success(Unit.Instance);

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, object value)
        => DataResult<U>.Success(ops.Empty());
}


//IdentifierListObjectStreamCodec encodes a list of recipe identifiers for the RECIPES component
internal sealed class IdentifierListObjectStreamCodec : StreamCodec<RegistryFriendlyByteBuf, object>
{
    public object Decode(RegistryFriendlyByteBuf buf)
    {
        var count = buf.ReadVarInt();
        var result = new List<Identifier>(count);
        for (var i = 0; i < count; i++) result.Add(buf.ReadIdentifier());
        return result;
    }

    public void Encode(RegistryFriendlyByteBuf buf, object value)
    {
        var list = (IReadOnlyList<Identifier>)value;
        buf.WriteVarInt(list.Count);
        foreach (var id in list) buf.WriteIdentifier(id);
    }
}
