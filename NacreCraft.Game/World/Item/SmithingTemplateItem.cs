using NacreCraft.Network.Chat;
using ChatComponent = NacreCraft.Network.Chat.Component;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Items;

//SmithingTemplateItem a smithing template item, maps to vanilla net.minecraft.world.item.SmithingTemplateItem
//The tooltip text and slot icon lists are data; the smithing menu itself is not ported
public sealed class SmithingTemplateItem(
    string name,
    ChatComponent appliesTo,
    ChatComponent ingredients,
    ChatComponent baseSlotDescription,
    ChatComponent additionsSlotDescription,
    IReadOnlyList<Identifier> baseSlotEmptyIcons,
    IReadOnlyList<Identifier> additionalSlotEmptyIcons) : Item
{
    private readonly string _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    public ChatComponent AppliesTo => appliesTo;
    public ChatComponent Ingredients => ingredients;

    public ChatComponent GetBaseSlotDescription() => baseSlotDescription;

    public ChatComponent GetAdditionSlotDescription() => additionsSlotDescription;

    public IReadOnlyList<Identifier> GetBaseSlotEmptyIcons()
        => baseSlotEmptyIcons;

    public IReadOnlyList<Identifier> GetAdditionalSlotEmptyIcons()
        => additionalSlotEmptyIcons;

    public static SmithingTemplateItem CreateArmorTrimTemplate(string name)
        => new(name,
            ChatComponent.Translatable("item.smithing_template.armor_trim.applies_to"),
            ChatComponent.Translatable("item.smithing_template.armor_trim.ingredients"),
            ChatComponent.Translatable("item.smithing_template.armor_trim.base_slot_description"),
            ChatComponent.Translatable("item.smithing_template.armor_trim.additions_slot_description"),
            new[]
            {
                Identifier.WithDefaultNamespace("item/empty_armor_slot_helmet"),
                Identifier.WithDefaultNamespace("item/empty_armor_slot_chestplate"),
                Identifier.WithDefaultNamespace("item/empty_armor_slot_leggings"),
                Identifier.WithDefaultNamespace("item/empty_armor_slot_boots"),
            },
            new[]
            {
                Identifier.WithDefaultNamespace("item/empty_slot_ingot"),
                Identifier.WithDefaultNamespace("item/empty_slot_diamond"),
                Identifier.WithDefaultNamespace("item/empty_slot_emerald"),
                Identifier.WithDefaultNamespace("item/empty_slot_amethyst_shard"),
            });

    public static SmithingTemplateItem CreateNetheriteUpgradeTemplate(string name)
        => new(name,
            ChatComponent.Translatable("item.smithing_template.netherite_upgrade.applies_to"),
            ChatComponent.Translatable("item.smithing_template.netherite_upgrade.ingredients"),
            ChatComponent.Translatable("item.smithing_template.netherite_upgrade.base_slot_description"),
            ChatComponent.Translatable("item.smithing_template.netherite_upgrade.additions_slot_description"),
            new[] { Identifier.WithDefaultNamespace("item/empty_armor_slot_helmet") },
            new[] { Identifier.WithDefaultNamespace("item/empty_slot_ingot") });
}
