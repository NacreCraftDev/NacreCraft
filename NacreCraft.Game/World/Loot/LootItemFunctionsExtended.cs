using NacreCraft.Codec;
using NacreCraft.Commands;
using NacreCraft.Commands.Exceptions;
using NacreCraft.Game.Commands.Arguments;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Items.Slots;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Logging;
using NacreCraft.Nbt;
using NacreCraft.Network.Chat;
using NacreCraft.Network.Protocol.Login;
using NacreCraft.Registry;
using NacreCraft.Registry.Codec;
using NacreCraft.Registry.Context;
using NacreCraft.Registry.EntityAttribute;
using NacreCraft.Storage;
using NacreCraft.Util;
using RegEntity = NacreCraft.Registry.Entity;
using ChatComponent = NacreCraft.Network.Chat.Component;

namespace NacreCraft.Game.World.Loot;

//SetItemFunction replaces the stack's item while keeping count and components, maps to vanilla SetItemFunction
public sealed record SetItemFunction(Holder<Item> Item, IReadOnlyList<LootItemCondition> Conditions)
    : LootItemConditionalFunction(Conditions)
{
    public static readonly MapCodec<LootItemFunction> MAP_CODEC =
        RecordCodecBuilder.Of2<LootItemFunction, Holder<Item>, IReadOnlyList<LootItemCondition>>(
            NacreCraft.Registry.Item.CODEC.FieldOf("item")
                .ForGetter<LootItemFunction, Holder<Item>>(f => ((SetItemFunction)f).Item),
            LootItemConditions.TYPED_CODEC.ListOf().OptionalFieldOf("conditions", Array.Empty<LootItemCondition>())
                .ForGetter<LootItemFunction, IReadOnlyList<LootItemCondition>>(f => f.Conditions),
            (item, conditions) => new SetItemFunction(item, conditions));

    public override Identifier TypeId => Identifier.WithDefaultNamespace("set_item");

    public override MapCodec<LootItemFunction> Codec() => MAP_CODEC;

    protected override ItemStack Run(ItemStack stack, LootContext context)
        => stack.TransmuteCopy(Item.Value, stack.GetCount());
}

//SetCustomDataFunction merges a compound tag into the stack's custom_data component, maps to vanilla SetCustomDataFunction
public sealed record SetCustomDataFunction(CompoundTag Tag, IReadOnlyList<LootItemCondition> Conditions)
    : LootItemConditionalFunction(Conditions)
{
    public static readonly MapCodec<LootItemFunction> MAP_CODEC =
        RecordCodecBuilder.Of2<LootItemFunction, CompoundTag, IReadOnlyList<LootItemCondition>>(
            TagParser<Tag>.LenientCodec.FieldOf("tag")
                .ForGetter<LootItemFunction, CompoundTag>(f => ((SetCustomDataFunction)f).Tag),
            LootItemConditions.TYPED_CODEC.ListOf().OptionalFieldOf("conditions", Array.Empty<LootItemCondition>())
                .ForGetter<LootItemFunction, IReadOnlyList<LootItemCondition>>(f => f.Conditions),
            (tag, conditions) => new SetCustomDataFunction(tag, conditions));

    public override Identifier TypeId => Identifier.WithDefaultNamespace("set_custom_data");

    public override MapCodec<LootItemFunction> Codec() => MAP_CODEC;

    protected override ItemStack Run(ItemStack stack, LootContext context)
    {
        if (stack.IsEmpty()) return stack;
        CustomData.Update(DataComponents.CUSTOM_DATA, stack, target => target.Merge(Tag));
        return stack;
    }
}

//LootNbtSource supplies the NBT copied by copy_custom_data, maps to vanilla NbtProvider
public interface LootNbtSource
{
    Tag? Get(LootContext context);
}

//LootStorageNbt optional hook resolving command storage from a level, installed by the server
public static class LootStorageNbt
{
    public static Func<ServerLevel, CommandStorage?>? Resolver { get; set; }
}

//ContextLootNbtSource reads an entity or block entity's NBT from the loot context
public sealed record ContextLootNbtSource(string Target) : LootNbtSource
{
    public Tag? Get(LootContext context)
    {
        if (Target == "block_entity")
            return context.GetOptionalParameter(LootContextParams.BlockEntity)?.SaveWithFullMetadata();
        RegEntity? entity = Target switch
        {
            "this" => context.GetOptionalParameter(LootContextParams.ThisEntity),
            "attacker" => context.GetOptionalParameter(LootContextParams.AttackingEntity),
            "direct_attacker" => context.GetOptionalParameter(LootContextParams.DirectAttackingEntity),
            "attacking_player" => context.GetOptionalParameter(LootContextParams.LastDamagePlayer),
            "target_entity" => context.GetOptionalParameter(LootContextParams.TargetEntity),
            "interacting_entity" => context.GetOptionalParameter(LootContextParams.InteractingEntity),
            _ => null,
        };
        if (entity is null) return new CompoundTag();
        var tag = new CompoundTag();
        entity.SaveWithoutId(tag);
        return tag;
    }
}

//StorageLootNbtSource reads command storage NBT by registry identifier
public sealed record StorageLootNbtSource(Identifier Id) : LootNbtSource
{
    public Tag? Get(LootContext context)
        => LootStorageNbt.Resolver?.Invoke(context.Level)?.Get(Id) ?? new CompoundTag();
}

//LootNbtSourceCodec decodes a context source name or a typed context/storage provider object
internal sealed class LootNbtSourceCodec : ScalarCodec<LootNbtSource>
{
    private static readonly Identifier ContextId = Identifier.WithDefaultNamespace("context");
    private static readonly Identifier StorageId = Identifier.WithDefaultNamespace("storage");

    public override DataResult<LootNbtSource> Parse<U>(DynamicOps<U> ops, U input)
    {
        var text = ops.GetStringValue(input);
        if (text.Result().IsPresent)
            return DataResult<LootNbtSource>.Success(new ContextLootNbtSource(text.GetOrThrow()));
        return ops.GetMap(input).FlatMap(map =>
        {
            var typeTag = map.Get("type");
            if (!typeTag.IsPresent)
                return DataResult<LootNbtSource>.Error(() => "NBT source object is missing the type field");
            var typeResult = IdentifierCodec.Instance.Parse(ops, typeTag.Get());
            if (!typeResult.Result().IsPresent)
                return DataResult<LootNbtSource>.Error(() => typeResult.ErrorMessage ?? "Invalid NBT source type");
            var type = typeResult.GetOrThrow();
            if (type == ContextId)
            {
                var targetTag = map.Get("target");
                if (!targetTag.IsPresent)
                    return DataResult<LootNbtSource>.Error(() => "Context NBT source is missing the target field");
                var target = ops.GetStringValue(targetTag.Get());
                return target.Result().IsPresent
                    ? DataResult<LootNbtSource>.Success(new ContextLootNbtSource(target.GetOrThrow()))
                    : DataResult<LootNbtSource>.Error(() => "Context NBT source target must be a string");
            }
            if (type == StorageId)
            {
                var sourceTag = map.Get("source");
                if (!sourceTag.IsPresent)
                    return DataResult<LootNbtSource>.Error(() => "Storage NBT source is missing the source field");
                var source = IdentifierCodec.Instance.Parse(ops, sourceTag.Get());
                return source.Result().IsPresent
                    ? DataResult<LootNbtSource>.Success(new StorageLootNbtSource(source.GetOrThrow()))
                    : DataResult<LootNbtSource>.Error(() => source.ErrorMessage ?? "Storage NBT source id is invalid");
            }
            return DataResult<LootNbtSource>.Error(() => $"Unknown NBT source type: {type}");
        });
    }

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, LootNbtSource value)
    {
        if (value is ContextLootNbtSource context)
            return DataResult<U>.Success(ops.CreateString(context.Target));
        if (value is StorageLootNbtSource storage)
        {
            var builder = ops.MapBuilder();
            builder.Add("type", IdentifierCodec.Instance.EncodeStart(ops, StorageId).GetOrThrow());
            builder.Add("source", IdentifierCodec.Instance.EncodeStart(ops, storage.Id).GetOrThrow());
            return builder.Build(ops.Empty());
        }
        return DataResult<U>.Error(() => "Unknown NBT source cannot be encoded");
    }
}

//CopyCustomDataFunction copies NBT paths from a source onto the stack custom_data component, maps to vanilla CopyCustomDataFunction
public sealed record CopyCustomDataFunction(LootNbtSource Source, IReadOnlyList<CopyCustomDataFunction.CopyOperation> Operations,
    IReadOnlyList<LootItemCondition> Conditions) : LootItemConditionalFunction(Conditions)
{
    public enum CopyMergeStrategy
    {
        Replace,
        Append,
        Merge,
    }

    //MergeStrategyCodec must initialize before MAP_CODEC touches the nested CopyOperation codec
    public static readonly Codec<CopyMergeStrategy> MergeStrategyCodec = Codecs.String.ComapFlatMap(
        name => name switch
        {
            "replace" => DataResult<CopyMergeStrategy>.Success(CopyMergeStrategy.Replace),
            "append" => DataResult<CopyMergeStrategy>.Success(CopyMergeStrategy.Append),
            "merge" => DataResult<CopyMergeStrategy>.Success(CopyMergeStrategy.Merge),
            _ => DataResult<CopyMergeStrategy>.Error(() => $"Unknown copy merge strategy: {name}"),
        },
        strategy => strategy switch
        {
            CopyMergeStrategy.Append => "append",
            CopyMergeStrategy.Merge => "merge",
            _ => "replace",
        });

    public static readonly MapCodec<LootItemFunction> MAP_CODEC =
        RecordCodecBuilder.Of3<LootItemFunction, LootNbtSource, IReadOnlyList<CopyCustomDataFunction.CopyOperation>,
            IReadOnlyList<LootItemCondition>>(
            new LootNbtSourceCodec().FieldOf("source")
                .ForGetter<LootItemFunction, LootNbtSource>(f => ((CopyCustomDataFunction)f).Source),
            CopyOperation.Codec.ListOf().FieldOf("ops")
                .ForGetter<LootItemFunction, IReadOnlyList<CopyCustomDataFunction.CopyOperation>>(
                    f => ((CopyCustomDataFunction)f).Operations),
            LootItemConditions.TYPED_CODEC.ListOf().OptionalFieldOf("conditions", Array.Empty<LootItemCondition>())
                .ForGetter<LootItemFunction, IReadOnlyList<LootItemCondition>>(f => f.Conditions),
            (source, ops, conditions) => new CopyCustomDataFunction(source, ops, conditions));

    public sealed record CopyOperation(NbtPath SourcePath, NbtPath TargetPath, CopyMergeStrategy Operation)
    {
        public static readonly Codec<CopyOperation> Codec = RecordCodecBuilder.Of3(
            new NbtPathCodec().FieldOf("source").ForGetter((CopyOperation value) => value.SourcePath),
            new NbtPathCodec().FieldOf("target").ForGetter((CopyOperation value) => value.TargetPath),
            MergeStrategyCodec.FieldOf("op").ForGetter((CopyOperation value) => value.Operation),
            (source, target, operation) => new CopyOperation(source, target, operation));

        public void Apply(Func<Tag> target, Tag source)
        {
            try
            {
                var sourceTags = SourcePath.Get(source);
                if (sourceTags.Count == 0) return;
                switch (Operation)
                {
                    case CopyMergeStrategy.Replace:
                        TargetPath.Set(target(), sourceTags[^1]);
                        break;
                    case CopyMergeStrategy.Append:
                        foreach (var targetTag in TargetPath.GetOrCreate(target(), () => new ListTag()))
                            if (targetTag is ListTag list)
                                foreach (var sourceTag in sourceTags)
                                    list.Add(sourceTag.Copy());
                        break;
                    case CopyMergeStrategy.Merge:
                        foreach (var targetTag in TargetPath.GetOrCreate(target(), () => new CompoundTag()))
                            if (targetTag is CompoundTag compound)
                                foreach (var sourceTag in sourceTags)
                                    if (sourceTag is CompoundTag sourceCompound)
                                        compound.Merge(sourceCompound);
                        break;
                }
            }
            catch (CommandSyntaxException)
            {
            }
        }
    }

    public override Identifier TypeId => Identifier.WithDefaultNamespace("copy_custom_data");

    public override MapCodec<LootItemFunction> Codec() => MAP_CODEC;

    protected override ItemStack Run(ItemStack stack, LootContext context)
    {
        if (stack.IsEmpty()) return stack;
        var sourceTag = Source.Get(context);
        if (sourceTag is null) return stack;
        CompoundTag? result = null;
        Tag LazyTarget() => result ??= (stack.Get<object>(DataComponents.CUSTOM_DATA) as CustomData
                                        ?? CustomData.Empty).CopyTag();
        foreach (var operation in Operations) operation.Apply(LazyTarget, sourceTag);
        if (result is not null) CustomData.Set(DataComponents.CUSTOM_DATA, stack, result);
        return stack;
    }
}

//NbtPathCodec encodes NBT paths by their string representation
internal sealed class NbtPathCodec : ScalarCodec<NbtPath>
{
    public override DataResult<NbtPath> Parse<U>(DynamicOps<U> ops, U input)
    {
        var text = ops.GetStringValue(input);
        if (!text.Result().IsPresent)
            return DataResult<NbtPath>.Error(() => "NBT path must be a string");
        try
        {
            return DataResult<NbtPath>.Success(NbtPath.Of(text.GetOrThrow()));
        }
        catch (Exception e)
        {
            return DataResult<NbtPath>.Error(() => e.Message);
        }
    }

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, NbtPath value)
        => DataResult<U>.Success(ops.CreateString(value.ToString()));
}

//LootNameValue the display name read from a copy_name source
public sealed record LootNameValue(ChatComponent? Name);

//LootNameSources source codec for copy_name, maps to vanilla LootContextArg.ENTITY_OR_BLOCK
public static class LootNameSources
{
    public static readonly LootContextArgCodec<LootNameValue> Codec =
        new LootContextArgCodec<LootNameValue>()
            .Add<RegEntity>("this", LootContextParams.ThisEntity, EntityName)
            .Add<RegEntity>("attacker", LootContextParams.AttackingEntity, EntityName)
            .Add<RegEntity>("direct_attacker", LootContextParams.DirectAttackingEntity, EntityName)
            .Add<Player>("attacking_player", LootContextParams.LastDamagePlayer, EntityName)
            .Add<RegEntity>("target_entity", LootContextParams.TargetEntity, EntityName)
            .Add<RegEntity>("interacting_entity", LootContextParams.InteractingEntity, EntityName)
            .Add<BlockEntity>("block_entity", LootContextParams.BlockEntity,
                blockEntity => new LootNameValue(blockEntity.CollectComponents().Get<object>(DataComponents.CUSTOM_NAME) as ChatComponent));

    private static LootNameValue EntityName(RegEntity entity)
        => new(entity.CustomName is { } name ? ChatComponent.Literal(name) : null);

    private static LootNameValue EntityName(Player player)
        => new(player.CustomName is { } name ? ChatComponent.Literal(name) : null);
}

//CopyNameFunction copies a custom name from an entity or block entity source, maps to vanilla CopyNameFunction
public sealed record CopyNameFunction(LootContextArg<LootNameValue> Source, IReadOnlyList<LootItemCondition> Conditions)
    : LootItemConditionalFunction(Conditions)
{
    public static readonly MapCodec<LootItemFunction> MAP_CODEC =
        RecordCodecBuilder.Of2<LootItemFunction, LootContextArg<LootNameValue>, IReadOnlyList<LootItemCondition>>(
            LootNameSources.Codec.FieldOf("source")
                .ForGetter<LootItemFunction, LootContextArg<LootNameValue>>(f => ((CopyNameFunction)f).Source),
            LootItemConditions.TYPED_CODEC.ListOf().OptionalFieldOf("conditions", Array.Empty<LootItemCondition>())
                .ForGetter<LootItemFunction, IReadOnlyList<LootItemCondition>>(f => f.Conditions),
            (source, conditions) => new CopyNameFunction(source, conditions));

    public override Identifier TypeId => Identifier.WithDefaultNamespace("copy_name");

    public override MapCodec<LootItemFunction> Codec() => MAP_CODEC;

    protected override ItemStack Run(ItemStack stack, LootContext context)
    {
        if (stack.IsEmpty()) return stack;
        if (Source.Get(context) is { Name: { } name }) stack.Set<object>(DataComponents.CUSTOM_NAME, name);
        return stack;
    }
}

//SetAttributesModifier one modifier entry written by set_attributes, maps to vanilla SetAttributesFunction.Modifier
public sealed record SetAttributesModifier(Identifier Id, Holder<NacreCraft.Registry.EntityAttribute.Attribute> Attribute, AttributeOperation Operation,
    NumberProvider Amount, IReadOnlyList<EquipmentSlotGroup> Slots)
{
    public static readonly Codec<SetAttributesModifier> Codec = RecordCodecBuilder.Of5(
        IdentifierCodec.Instance.FieldOf("id").ForGetter((SetAttributesModifier value) => value.Id),
        HolderSetCodecs.AttributeRef.FieldOf("attribute").ForGetter((SetAttributesModifier value) => value.Attribute),
        AttributeModifier.OperationCodec.FieldOf("operation").ForGetter((SetAttributesModifier value) => value.Operation),
        NumberProviders.CODEC.FieldOf("amount").ForGetter((SetAttributesModifier value) => value.Amount),
        ExtraCodecs.NonEmptyList(ExtraCodecs.CompactList(EquipmentSlotGroups.Codec)).FieldOf("slot")
            .ForGetter((SetAttributesModifier value) => value.Slots),
        (id, attribute, operation, amount, slots) => new SetAttributesModifier(id, attribute, operation, amount, slots));
}

//SetAttributesFunction adds attribute modifiers to the stack, maps to vanilla SetAttributesFunction
public sealed record SetAttributesFunction(IReadOnlyList<SetAttributesModifier> Modifiers, bool Replace,
    IReadOnlyList<LootItemCondition> Conditions) : LootItemConditionalFunction(Conditions)
{
    public static readonly MapCodec<LootItemFunction> MAP_CODEC =
        RecordCodecBuilder.Of3<LootItemFunction, IReadOnlyList<SetAttributesModifier>, bool, IReadOnlyList<LootItemCondition>>(
            SetAttributesModifier.Codec.ListOf().FieldOf("modifiers")
                .ForGetter<LootItemFunction, IReadOnlyList<SetAttributesModifier>>(f => ((SetAttributesFunction)f).Modifiers),
            Codecs.Bool.OptionalFieldOf("replace", true)
                .ForGetter<LootItemFunction, bool>(f => ((SetAttributesFunction)f).Replace),
            LootItemConditions.TYPED_CODEC.ListOf().OptionalFieldOf("conditions", Array.Empty<LootItemCondition>())
                .ForGetter<LootItemFunction, IReadOnlyList<LootItemCondition>>(f => f.Conditions),
            (modifiers, replace, conditions) => new SetAttributesFunction(modifiers, replace, conditions));

    public override Identifier TypeId => Identifier.WithDefaultNamespace("set_attributes");

    public override MapCodec<LootItemFunction> Codec() => MAP_CODEC;

    protected override ItemStack Run(ItemStack stack, LootContext context)
    {
        if (stack.IsEmpty()) return stack;
        var current = Replace
            ? ItemAttributeModifiers.Empty
            : stack.Get<object>(DataComponents.ATTRIBUTE_MODIFIERS) as ItemAttributeModifiers ?? ItemAttributeModifiers.Empty;
        foreach (var modifier in Modifiers)
        {
            var slot = modifier.Slots[context.Random.NextInt(modifier.Slots.Count)];
            var attributeModifier = new AttributeModifier(modifier.Id, modifier.Amount.GetFloat(context), modifier.Operation);
            current = current.WithModifierAdded(modifier.Attribute, attributeModifier, slot);
        }
        stack.Set<object>(DataComponents.ATTRIBUTE_MODIFIERS, current);
        return stack;
    }
}

//SetContentsFunction fills a container component from loot pool entries, maps to vanilla SetContainerContents
public sealed record SetContentsFunction(ContainerComponentManipulator Component,
    IReadOnlyList<LootPoolEntryContainer> Entries, IReadOnlyList<LootItemCondition> Conditions)
    : LootItemConditionalFunction(Conditions)
{
    public static readonly MapCodec<LootItemFunction> MAP_CODEC =
        RecordCodecBuilder.Of3<LootItemFunction, ContainerComponentManipulator, IReadOnlyList<LootPoolEntryContainer>,
            IReadOnlyList<LootItemCondition>>(
            ContainerComponentManipulators.CODEC.FieldOf("component")
                .ForGetter<LootItemFunction, ContainerComponentManipulator>(f => ((SetContentsFunction)f).Component),
            LootPoolEntries.CODEC.ListOf().FieldOf("entries")
                .ForGetter<LootItemFunction, IReadOnlyList<LootPoolEntryContainer>>(f => ((SetContentsFunction)f).Entries),
            LootItemConditions.TYPED_CODEC.ListOf().OptionalFieldOf("conditions", Array.Empty<LootItemCondition>())
                .ForGetter<LootItemFunction, IReadOnlyList<LootItemCondition>>(f => f.Conditions),
            (component, entries, conditions) => new SetContentsFunction(component, entries, conditions));

    public override Identifier TypeId => Identifier.WithDefaultNamespace("set_contents");

    public override MapCodec<LootItemFunction> Codec() => MAP_CODEC;

    protected override ItemStack Run(ItemStack stack, LootContext context)
    {
        if (stack.IsEmpty()) return stack;
        var contents = new List<ItemStack>();
        var splitter = LootTable.CreateStackSplitter(context.Level, contents.Add);
        foreach (var entry in Entries)
            entry.Expand(context, expanded => expanded.CreateItemStack(splitter, context));
        Component.SetContents(stack, contents);
        return stack;
    }
}

//ModifyContentsFunction applies a loot function to every entry of a container component, maps to vanilla ModifyContainerContents
public sealed record ModifyContentsFunction(ContainerComponentManipulator Component, LootItemFunction Modifier,
    IReadOnlyList<LootItemCondition> Conditions) : LootItemConditionalFunction(Conditions)
{
    public static readonly MapCodec<LootItemFunction> MAP_CODEC =
        RecordCodecBuilder.Of3<LootItemFunction, ContainerComponentManipulator, LootItemFunction,
            IReadOnlyList<LootItemCondition>>(
            ContainerComponentManipulators.CODEC.FieldOf("component")
                .ForGetter<LootItemFunction, ContainerComponentManipulator>(f => ((ModifyContentsFunction)f).Component),
            LootItemFunctions.ROOT_CODEC.FieldOf("modifier")
                .ForGetter<LootItemFunction, LootItemFunction>(f => ((ModifyContentsFunction)f).Modifier),
            LootItemConditions.TYPED_CODEC.ListOf().OptionalFieldOf("conditions", Array.Empty<LootItemCondition>())
                .ForGetter<LootItemFunction, IReadOnlyList<LootItemCondition>>(f => f.Conditions),
            (component, modifier, conditions) => new ModifyContentsFunction(component, modifier, conditions));

    public override Identifier TypeId => Identifier.WithDefaultNamespace("modify_contents");

    public override MapCodec<LootItemFunction> Codec() => MAP_CODEC;

    protected override ItemStack Run(ItemStack stack, LootContext context)
    {
        if (stack.IsEmpty()) return stack;
        Component.ModifyItems(stack, item => Modifier.Apply(item, context));
        return stack;
    }
}

//SetLootTableFunction stamps a loot table and seed onto a container item, maps to vanilla SetContainerLootTable
public sealed record SetLootTableFunction(ResourceKey<NacreCraft.Registry.LootTable> Name, long Seed,
    Holder<NacreCraft.Registry.BlockEntityType<object>> Type, IReadOnlyList<LootItemCondition> Conditions)
    : LootItemConditionalFunction(Conditions)
{
    private static readonly Codec<ResourceKey<NacreCraft.Registry.LootTable>> NameCodec =
        IdentifierCodec.Instance.ComapFlatMap(
            id => DataResult<ResourceKey<NacreCraft.Registry.LootTable>>.Success(
                ResourceKey<NacreCraft.Registry.LootTable>.Create(Registries.LOOT_TABLE, id)),
            key => key.Identifier);

    public static readonly MapCodec<LootItemFunction> MAP_CODEC =
        RecordCodecBuilder.Of4<LootItemFunction, ResourceKey<NacreCraft.Registry.LootTable>, long,
            Holder<NacreCraft.Registry.BlockEntityType<object>>, IReadOnlyList<LootItemCondition>>(
            NameCodec.FieldOf("name")
                .ForGetter<LootItemFunction, ResourceKey<NacreCraft.Registry.LootTable>>(f => ((SetLootTableFunction)f).Name),
            Codecs.Long.OptionalFieldOf("seed", 0L)
                .ForGetter<LootItemFunction, long>(f => ((SetLootTableFunction)f).Seed),
            HolderSetCodecs.BlockEntityTypeRef.FieldOf("type")
                .ForGetter<LootItemFunction, Holder<NacreCraft.Registry.BlockEntityType<object>>>(
                    f => ((SetLootTableFunction)f).Type),
            LootItemConditions.TYPED_CODEC.ListOf().OptionalFieldOf("conditions", Array.Empty<LootItemCondition>())
                .ForGetter<LootItemFunction, IReadOnlyList<LootItemCondition>>(f => f.Conditions),
            (name, seed, type, conditions) => new SetLootTableFunction(name, seed, type, conditions));

    public override Identifier TypeId => Identifier.WithDefaultNamespace("set_loot_table");

    public override MapCodec<LootItemFunction> Codec() => MAP_CODEC;

    protected override ItemStack Run(ItemStack stack, LootContext context)
    {
        if (stack.IsEmpty()) return stack;
        stack.Set<object>(DataComponents.CONTAINER_LOOT, new SeededContainerLoot(Name, Seed));
        return stack;
    }
}

//NameResolution resolves a chat component against an entity target, shared by set_name and set_lore
internal static class LootNameResolution
{
    public static ChatComponent Resolve(ChatComponent component, LootContext context, LootContext.EntityTarget? target)
    {
        if (target is not { } entityTarget) return component;
        var entity = LootContext.EntityTargets.GetEntity(entityTarget, context);
        if (entity is null) return component;
        try
        {
            var source = new CommandSourceStack(entity.GetDisplayName(),
                (int)NacreCraft.Registry.PermissionLevel.Gamemasters, TextWriter.Null);
            return ComponentUtils.Resolve(ResolutionContext.Create(source), component);
        }
        catch (Exception e)
        {
            Log.Warning($"Failed to resolve text component: {e.Message}");
            return component;
        }
    }
}

//SetLoreFunction edits the stack's lore lines, maps to vanilla SetLoreFunction
public sealed record SetLoreFunction(IReadOnlyList<ChatComponent> Lore, ListOperation Mode,
    Optional<LootContext.EntityTarget> ResolutionContext, IReadOnlyList<LootItemCondition> Conditions)
    : LootItemConditionalFunction(Conditions)
{
    private static readonly Codec<IReadOnlyList<ChatComponent>> LoreCodec = ComponentSerialization.JsonCodec.ListOf()
        .ComapFlatMap(
            lore => lore.Count <= ItemLore.MaxLines
                ? DataResult<IReadOnlyList<ChatComponent>>.Success(lore)
                : DataResult<IReadOnlyList<ChatComponent>>.Error(() => $"Lore exceeds {ItemLore.MaxLines} lines"),
            lore => lore);

    public static readonly MapCodec<LootItemFunction> MAP_CODEC =
        RecordCodecBuilder.Of4<LootItemFunction, IReadOnlyList<ChatComponent>, ListOperation,
            Optional<LootContext.EntityTarget>, IReadOnlyList<LootItemCondition>>(
            LoreCodec.FieldOf("lore")
                .ForGetter<LootItemFunction, IReadOnlyList<ChatComponent>>(f => ((SetLoreFunction)f).Lore),
            ListOperations.FieldFor<LootItemFunction>(256, f => ((SetLoreFunction)f).Mode),
            LootContext.EntityTargets.Codec.OptionalFieldOf("entity")
                .ForGetter<LootItemFunction, Optional<LootContext.EntityTarget>>(f => ((SetLoreFunction)f).ResolutionContext),
            LootItemConditions.TYPED_CODEC.ListOf().OptionalFieldOf("conditions", Array.Empty<LootItemCondition>())
                .ForGetter<LootItemFunction, IReadOnlyList<LootItemCondition>>(f => f.Conditions),
            (lore, mode, resolutionContext, conditions) => new SetLoreFunction(lore, mode, resolutionContext, conditions));

    public override Identifier TypeId => Identifier.WithDefaultNamespace("set_lore");

    public override MapCodec<LootItemFunction> Codec() => MAP_CODEC;

    protected override ItemStack Run(ItemStack stack, LootContext context)
    {
        if (stack.IsEmpty()) return stack;
        var old = stack.Get<object>(DataComponents.LORE) as ItemLore ?? ItemLore.Empty;
        var resolved = Lore.Select(line =>
            LootNameResolution.Resolve(line, context,
                ResolutionContext.IsPresent ? ResolutionContext.Get() : null)).ToList();
        var lines = Mode.Apply(old.Lines, resolved, ItemLore.MaxLines);
        stack.Set<object>(DataComponents.LORE, new ItemLore(lines));
        return stack;
    }
}

//FillPlayerHeadFunction fills a player head profile from a player entity target, maps to vanilla FillPlayerHead
public sealed record FillPlayerHeadFunction(LootContext.EntityTarget EntityTarget, IReadOnlyList<LootItemCondition> Conditions)
    : LootItemConditionalFunction(Conditions)
{
    public static readonly MapCodec<LootItemFunction> MAP_CODEC =
        RecordCodecBuilder.Of2<LootItemFunction, LootContext.EntityTarget, IReadOnlyList<LootItemCondition>>(
            LootContext.EntityTargets.Codec.FieldOf("entity")
                .ForGetter<LootItemFunction, LootContext.EntityTarget>(f => ((FillPlayerHeadFunction)f).EntityTarget),
            LootItemConditions.TYPED_CODEC.ListOf().OptionalFieldOf("conditions", Array.Empty<LootItemCondition>())
                .ForGetter<LootItemFunction, IReadOnlyList<LootItemCondition>>(f => f.Conditions),
            (entityTarget, conditions) => new FillPlayerHeadFunction(entityTarget, conditions));

    public override Identifier TypeId => Identifier.WithDefaultNamespace("fill_player_head");

    public override MapCodec<LootItemFunction> Codec() => MAP_CODEC;

    protected override ItemStack Run(ItemStack stack, LootContext context)
    {
        if (stack.IsEmpty() || stack.GetItem().Id != Identifier.WithDefaultNamespace("player_head")) return stack;
        var entity = LootContext.EntityTargets.GetEntity(EntityTarget, context);
        if (entity is ServerPlayer player)
            stack.Set<object>(DataComponents.PROFILE, ResolvableProfile.Of(player.Profile));
        return stack;
    }
}

//SetBannerPatternFunction writes or appends banner pattern layers, maps to vanilla SetBannerPatternFunction
public sealed record SetBannerPatternFunction(BannerPatternLayers Patterns, bool Append,
    IReadOnlyList<LootItemCondition> Conditions) : LootItemConditionalFunction(Conditions)
{
    public static readonly MapCodec<LootItemFunction> MAP_CODEC =
        RecordCodecBuilder.Of3<LootItemFunction, BannerPatternLayers, bool, IReadOnlyList<LootItemCondition>>(
            BannerPatternLayers.Codec.FieldOf("patterns")
                .ForGetter<LootItemFunction, BannerPatternLayers>(f => ((SetBannerPatternFunction)f).Patterns),
            Codecs.Bool.FieldOf("append")
                .ForGetter<LootItemFunction, bool>(f => ((SetBannerPatternFunction)f).Append),
            LootItemConditions.TYPED_CODEC.ListOf().OptionalFieldOf("conditions", Array.Empty<LootItemCondition>())
                .ForGetter<LootItemFunction, IReadOnlyList<LootItemCondition>>(f => f.Conditions),
            (patterns, append, conditions) => new SetBannerPatternFunction(patterns, append, conditions));

    public override Identifier TypeId => Identifier.WithDefaultNamespace("set_banner_pattern");

    public override MapCodec<LootItemFunction> Codec() => MAP_CODEC;

    protected override ItemStack Run(ItemStack stack, LootContext context)
    {
        if (stack.IsEmpty()) return stack;
        if (Append)
        {
            var existing = stack.Get<object>(DataComponents.BANNER_PATTERNS) as BannerPatternLayers
                           ?? BannerPatternLayers.Empty;
            var combined = new List<BannerPatternLayers.Layer>(existing.Layers);
            combined.AddRange(Patterns.Layers);
            stack.Set<object>(DataComponents.BANNER_PATTERNS, new BannerPatternLayers(combined));
        }
        else
        {
            stack.Set<object>(DataComponents.BANNER_PATTERNS, Patterns);
        }
        return stack;
    }
}

//FunctionReference calls another item modifier by id with loop detection, maps to vanilla FunctionReference
public sealed record FunctionReference(ResourceKey<NacreCraft.Registry.LootItemFunction> Name,
    IReadOnlyList<LootItemCondition> Conditions) : LootItemConditionalFunction(Conditions)
{
    private static readonly Codec<ResourceKey<NacreCraft.Registry.LootItemFunction>> NameCodec =
        IdentifierCodec.Instance.ComapFlatMap(
            id => DataResult<ResourceKey<NacreCraft.Registry.LootItemFunction>>.Success(
                ResourceKey<NacreCraft.Registry.LootItemFunction>.Create(Registries.ITEM_MODIFIER, id)),
            key => key.Identifier);

    public static readonly MapCodec<LootItemFunction> MAP_CODEC =
        RecordCodecBuilder.Of2<LootItemFunction, ResourceKey<NacreCraft.Registry.LootItemFunction>,
            IReadOnlyList<LootItemCondition>>(
            NameCodec.FieldOf("name")
                .ForGetter<LootItemFunction, ResourceKey<NacreCraft.Registry.LootItemFunction>>(
                    f => ((FunctionReference)f).Name),
            LootItemConditions.TYPED_CODEC.ListOf().OptionalFieldOf("conditions", Array.Empty<LootItemCondition>())
                .ForGetter<LootItemFunction, IReadOnlyList<LootItemCondition>>(f => f.Conditions),
            (name, conditions) => new FunctionReference(name, conditions));

    public override Identifier TypeId => Identifier.WithDefaultNamespace("reference");

    public override MapCodec<LootItemFunction> Codec() => MAP_CODEC;

    protected override ItemStack Run(ItemStack stack, LootContext context)
    {
        var function = LootItemModifiers.Resolve(Name.Identifier);
        if (function is null)
        {
            Log.Warning($"Unknown function: {Name.Identifier}");
            return stack;
        }
        if (context.PushVisitedElement(Name))
        {
            try
            {
                return function.Apply(stack, context);
            }
            finally
            {
                context.PopVisitedElement(Name);
            }
        }
        Log.Warning("Detected infinite loop in loot tables");
        return stack;
    }
}

//SequenceFunction composes several functions into one, maps to vanilla SequenceFunction
public sealed record SequenceFunction(IReadOnlyList<LootItemFunction> Functions) : LootItemFunction
{
    public static readonly MapCodec<LootItemFunction> MAP_CODEC =
        RecordCodecBuilder.Of1<LootItemFunction, IReadOnlyList<LootItemFunction>>(
            LootItemFunctions.TYPED_CODEC.ListOf().FieldOf("functions")
                .ForGetter<LootItemFunction, IReadOnlyList<LootItemFunction>>(f => ((SequenceFunction)f).Functions),
            functions => new SequenceFunction(functions));

    public static readonly Codec<LootItemFunction> INLINE_CODEC =
        LootItemFunctions.TYPED_CODEC.ListOf().Xmap(
            functions => (LootItemFunction)new SequenceFunction(functions),
            function => ((SequenceFunction)function).Functions);

    public IReadOnlyList<LootItemCondition> Conditions => Array.Empty<LootItemCondition>();

    public Identifier TypeId => Identifier.WithDefaultNamespace("sequence");

    public MapCodec<LootItemFunction> Codec() => MAP_CODEC;

    public ItemStack Apply(ItemStack stack, LootContext context)
    {
        foreach (var function in Functions) stack = function.Apply(stack, context);
        return stack;
    }
}

//SetFireworksFunction edits the fireworks component while keeping unspecified fields, maps to vanilla SetFireworksFunction
public sealed record SetFireworksFunction(Optional<ListOperations.StandAlone<FireworkExplosion>> Explosions,
    Optional<int> FlightDuration, IReadOnlyList<LootItemCondition> Conditions) : LootItemConditionalFunction(Conditions)
{
    private static readonly Fireworks DefaultValue = new(0, Array.Empty<FireworkExplosion>());

    public static readonly MapCodec<LootItemFunction> MAP_CODEC =
        RecordCodecBuilder.Of3<LootItemFunction, Optional<ListOperations.StandAlone<FireworkExplosion>>,
            Optional<int>, IReadOnlyList<LootItemCondition>>(
            ListOperations.StandAloneCodec(FireworkExplosion.Codec, 256).OptionalFieldOf("explosions")
                .ForGetter<LootItemFunction, Optional<ListOperations.StandAlone<FireworkExplosion>>>(
                    f => ((SetFireworksFunction)f).Explosions),
            ExtraCodecs.IntRange(0, 255).OptionalFieldOf("flight_duration")
                .ForGetter<LootItemFunction, Optional<int>>(f => ((SetFireworksFunction)f).FlightDuration),
            LootItemConditions.TYPED_CODEC.ListOf().OptionalFieldOf("conditions", Array.Empty<LootItemCondition>())
                .ForGetter<LootItemFunction, IReadOnlyList<LootItemCondition>>(f => f.Conditions),
            (explosions, flightDuration, conditions) => new SetFireworksFunction(explosions, flightDuration, conditions));

    public override Identifier TypeId => Identifier.WithDefaultNamespace("set_fireworks");

    public override MapCodec<LootItemFunction> Codec() => MAP_CODEC;

    protected override ItemStack Run(ItemStack stack, LootContext context)
    {
        if (stack.IsEmpty()) return stack;
        var old = stack.Get<object>(DataComponents.FIREWORKS) as Fireworks ?? DefaultValue;
        var flightDuration = FlightDuration.IsPresent ? FlightDuration.Get() : old.FlightDuration;
        var explosions = Explosions.IsPresent ? Explosions.Get().Apply(old.Explosions) : old.Explosions;
        stack.Set<object>(DataComponents.FIREWORKS, new Fireworks(flightDuration, explosions));
        return stack;
    }
}

//SetFireworkExplosionFunction edits a single firework explosion component, maps to vanilla SetFireworkExplosionFunction
public sealed record SetFireworkExplosionFunction(
    Optional<FireworkExplosion.ShapeKind> Shape,
    Optional<IReadOnlyList<int>> Colors,
    Optional<IReadOnlyList<int>> FadeColors,
    Optional<bool> Trail,
    Optional<bool> Twinkle,
    IReadOnlyList<LootItemCondition> Conditions) : LootItemConditionalFunction(Conditions)
{
    private static readonly FireworkExplosion DefaultValue = new(
        FireworkExplosion.ShapeKind.Small, Array.Empty<int>(), Array.Empty<int>(), false, false);

    public static readonly MapCodec<LootItemFunction> MAP_CODEC =
        RecordCodecBuilder.Of6<LootItemFunction, Optional<FireworkExplosion.ShapeKind>,
            Optional<IReadOnlyList<int>>, Optional<IReadOnlyList<int>>, Optional<bool>, Optional<bool>,
            IReadOnlyList<LootItemCondition>>(
            FireworkExplosion.ShapeCodec.OptionalFieldOf("shape")
                .ForGetter<LootItemFunction, Optional<FireworkExplosion.ShapeKind>>(
                    f => ((SetFireworkExplosionFunction)f).Shape),
            Codecs.Int.ListOf().OptionalFieldOf("colors")
                .ForGetter<LootItemFunction, Optional<IReadOnlyList<int>>>(
                    f => ((SetFireworkExplosionFunction)f).Colors),
            Codecs.Int.ListOf().OptionalFieldOf("fade_colors")
                .ForGetter<LootItemFunction, Optional<IReadOnlyList<int>>>(
                    f => ((SetFireworkExplosionFunction)f).FadeColors),
            Codecs.Bool.OptionalFieldOf("trail")
                .ForGetter<LootItemFunction, Optional<bool>>(f => ((SetFireworkExplosionFunction)f).Trail),
            Codecs.Bool.OptionalFieldOf("twinkle")
                .ForGetter<LootItemFunction, Optional<bool>>(f => ((SetFireworkExplosionFunction)f).Twinkle),
            LootItemConditions.TYPED_CODEC.ListOf().OptionalFieldOf("conditions", Array.Empty<LootItemCondition>())
                .ForGetter<LootItemFunction, IReadOnlyList<LootItemCondition>>(f => f.Conditions),
            (shape, colors, fadeColors, trail, twinkle, conditions) =>
                new SetFireworkExplosionFunction(shape, colors, fadeColors, trail, twinkle, conditions));

    public override Identifier TypeId => Identifier.WithDefaultNamespace("set_firework_explosion");

    public override MapCodec<LootItemFunction> Codec() => MAP_CODEC;

    protected override ItemStack Run(ItemStack stack, LootContext context)
    {
        if (stack.IsEmpty()) return stack;
        var old = stack.Get<object>(DataComponents.FIREWORK_EXPLOSION) as FireworkExplosion ?? DefaultValue;
        var shape = Shape.IsPresent ? Shape.Get() : old.Shape;
        var colors = Colors.IsPresent ? Colors.Get() : old.Colors;
        var fadeColors = FadeColors.IsPresent ? FadeColors.Get() : old.FadeColors;
        var trail = Trail.IsPresent ? Trail.Get() : old.Trail;
        var twinkle = Twinkle.IsPresent ? Twinkle.Get() : old.Twinkle;
        stack.Set<object>(DataComponents.FIREWORK_EXPLOSION,
            new FireworkExplosion(shape, colors, fadeColors, trail, twinkle));
        return stack;
    }
}

//SetBookCoverFunction edits the written book cover fields, maps to vanilla SetBookCoverFunction
public sealed record SetBookCoverFunction(Optional<Filterable<string>> Title, Optional<string> Author,
    Optional<int> Generation, IReadOnlyList<LootItemCondition> Conditions) : LootItemConditionalFunction(Conditions)
{
    public static readonly MapCodec<LootItemFunction> MAP_CODEC =
        RecordCodecBuilder.Of4<LootItemFunction, Optional<Filterable<string>>, Optional<string>, Optional<int>,
            IReadOnlyList<LootItemCondition>>(
            Filterable<string>.CodecOf(ExtraCodecs.StringLength(0, 32)).OptionalFieldOf("title")
                .ForGetter<LootItemFunction, Optional<Filterable<string>>>(
                    f => ((SetBookCoverFunction)f).Title),
            Codecs.String.OptionalFieldOf("author")
                .ForGetter<LootItemFunction, Optional<string>>(f => ((SetBookCoverFunction)f).Author),
            ExtraCodecs.IntRange(0, WrittenBookContent.MaxGeneration).OptionalFieldOf("generation")
                .ForGetter<LootItemFunction, Optional<int>>(f => ((SetBookCoverFunction)f).Generation),
            LootItemConditions.TYPED_CODEC.ListOf().OptionalFieldOf("conditions", Array.Empty<LootItemCondition>())
                .ForGetter<LootItemFunction, IReadOnlyList<LootItemCondition>>(f => f.Conditions),
            (title, author, generation, conditions) => new SetBookCoverFunction(title, author, generation, conditions));

    public override Identifier TypeId => Identifier.WithDefaultNamespace("set_book_cover");

    public override MapCodec<LootItemFunction> Codec() => MAP_CODEC;

    protected override ItemStack Run(ItemStack stack, LootContext context)
    {
        if (stack.IsEmpty()) return stack;
        var old = stack.Get<object>(DataComponents.WRITTEN_BOOK_CONTENT) as WrittenBookContent
                  ?? WrittenBookContent.Empty;
        var title = Title.IsPresent ? Title.Get() : old.Title;
        var author = Author.IsPresent ? Author.Get() : old.Author;
        var generation = Generation.IsPresent ? Generation.Get() : old.Generation;
        stack.Set<object>(DataComponents.WRITTEN_BOOK_CONTENT,
            new WrittenBookContent(title, author, generation, old.Pages, old.Resolved));
        return stack;
    }
}

//SetWrittenBookPagesFunction edits the pages of a written book, maps to vanilla SetWrittenBookPagesFunction
public sealed record SetWrittenBookPagesFunction(IReadOnlyList<Filterable<ChatComponent>> Pages,
    ListOperation PageOperation, IReadOnlyList<LootItemCondition> Conditions) : LootItemConditionalFunction(Conditions)
{
    public static readonly MapCodec<LootItemFunction> MAP_CODEC =
        RecordCodecBuilder.Of3<LootItemFunction, IReadOnlyList<Filterable<ChatComponent>>, ListOperation,
            IReadOnlyList<LootItemCondition>>(
            WrittenBookContent.PagesCodec.FieldOf("pages")
                .ForGetter<LootItemFunction, IReadOnlyList<Filterable<ChatComponent>>>(
                    f => ((SetWrittenBookPagesFunction)f).Pages),
            ListOperations.FieldFor<LootItemFunction>(int.MaxValue, f => ((SetWrittenBookPagesFunction)f).PageOperation),
            LootItemConditions.TYPED_CODEC.ListOf().OptionalFieldOf("conditions", Array.Empty<LootItemCondition>())
                .ForGetter<LootItemFunction, IReadOnlyList<LootItemCondition>>(f => f.Conditions),
            (pages, operation, conditions) => new SetWrittenBookPagesFunction(pages, operation, conditions));

    public override Identifier TypeId => Identifier.WithDefaultNamespace("set_written_book_pages");

    public override MapCodec<LootItemFunction> Codec() => MAP_CODEC;

    protected override ItemStack Run(ItemStack stack, LootContext context)
    {
        if (stack.IsEmpty()) return stack;
        var old = stack.Get<object>(DataComponents.WRITTEN_BOOK_CONTENT) as WrittenBookContent
                  ?? WrittenBookContent.Empty;
        var pages = PageOperation.Apply(old.Pages, Pages, int.MaxValue);
        stack.Set<object>(DataComponents.WRITTEN_BOOK_CONTENT, old.WithReplacedPages(pages));
        return stack;
    }
}

//SetWritableBookPagesFunction edits the pages of a writable book, maps to vanilla SetWritableBookPagesFunction
public sealed record SetWritableBookPagesFunction(IReadOnlyList<Filterable<string>> Pages,
    ListOperation PageOperation, IReadOnlyList<LootItemCondition> Conditions) : LootItemConditionalFunction(Conditions)
{
    public static readonly MapCodec<LootItemFunction> MAP_CODEC =
        RecordCodecBuilder.Of3<LootItemFunction, IReadOnlyList<Filterable<string>>, ListOperation,
            IReadOnlyList<LootItemCondition>>(
            WritableBookContent.PagesCodec.FieldOf("pages")
                .ForGetter<LootItemFunction, IReadOnlyList<Filterable<string>>>(
                    f => ((SetWritableBookPagesFunction)f).Pages),
            ListOperations.FieldFor<LootItemFunction>(WritableBookContent.MaxPages,
                f => ((SetWritableBookPagesFunction)f).PageOperation),
            LootItemConditions.TYPED_CODEC.ListOf().OptionalFieldOf("conditions", Array.Empty<LootItemCondition>())
                .ForGetter<LootItemFunction, IReadOnlyList<LootItemCondition>>(f => f.Conditions),
            (pages, operation, conditions) => new SetWritableBookPagesFunction(pages, operation, conditions));

    public override Identifier TypeId => Identifier.WithDefaultNamespace("set_writable_book_pages");

    public override MapCodec<LootItemFunction> Codec() => MAP_CODEC;

    protected override ItemStack Run(ItemStack stack, LootContext context)
    {
        if (stack.IsEmpty()) return stack;
        var old = stack.Get<object>(DataComponents.WRITABLE_BOOK_CONTENT) as WritableBookContent
                  ?? WritableBookContent.Empty;
        var pages = PageOperation.Apply(old.Pages, Pages, WritableBookContent.MaxPages);
        stack.Set<object>(DataComponents.WRITABLE_BOOK_CONTENT, old.WithReplacedPages(pages));
        return stack;
    }
}

//ToggleTooltipsFunction shows or hides components in the tooltip, maps to vanilla ToggleTooltips
public sealed record ToggleTooltipsFunction(Dictionary<DataComponentType<object>, bool> Toggles,
    IReadOnlyList<LootItemCondition> Conditions) : LootItemConditionalFunction(Conditions)
{
    public static readonly MapCodec<LootItemFunction> MAP_CODEC =
        RecordCodecBuilder.Of2<LootItemFunction, Dictionary<DataComponentType<object>, bool>,
            IReadOnlyList<LootItemCondition>>(
            Codecs.UnboundedMap(DataComponentType<object>.CODEC, Codecs.Bool).FieldOf("toggles")
                .ForGetter<LootItemFunction, Dictionary<DataComponentType<object>, bool>>(
                    f => ((ToggleTooltipsFunction)f).Toggles),
            LootItemConditions.TYPED_CODEC.ListOf().OptionalFieldOf("conditions", Array.Empty<LootItemCondition>())
                .ForGetter<LootItemFunction, IReadOnlyList<LootItemCondition>>(f => f.Conditions),
            (toggles, conditions) => new ToggleTooltipsFunction(toggles, conditions));

    public override Identifier TypeId => Identifier.WithDefaultNamespace("toggle_tooltips");

    public override MapCodec<LootItemFunction> Codec() => MAP_CODEC;

    protected override ItemStack Run(ItemStack stack, LootContext context)
    {
        if (stack.IsEmpty()) return stack;
        var display = stack.Get<object>(DataComponents.TOOLTIP_DISPLAY) as TooltipDisplay ?? TooltipDisplay.Default;
        foreach (var (type, shown) in Toggles) display = display.WithHidden(type, !shown);
        stack.Set<object>(DataComponents.TOOLTIP_DISPLAY, display);
        return stack;
    }
}

//ColorNumberProviderCodec accepts a number provider or a raw RGB integer, maps to vanilla COLOR_PROVIDER_CODEC
internal sealed class ColorNumberProviderCodec : ScalarCodec<NumberProvider>
{
    public override DataResult<NumberProvider> Parse<U>(DynamicOps<U> ops, U input)
    {
        var provider = NumberProviders.CODEC.Parse(ops, input);
        if (provider.Result().IsPresent) return provider;
        var color = ExtraCodecs.RgbColorCodec.Parse(ops, input);
        return color.Result().IsPresent
            ? DataResult<NumberProvider>.Success(ConstantValue.Exactly(color.GetOrThrow()))
            : DataResult<NumberProvider>.Error(() => color.ErrorMessage ?? "Invalid color provider");
    }

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, NumberProvider value)
        => NumberProviders.CODEC.EncodeStart(ops, value);
}

//SetCustomModelDataFunction edits the four custom model data lists, maps to vanilla SetCustomModelDataFunction
public sealed record SetCustomModelDataFunction(
    Optional<ListOperations.StandAlone<NumberProvider>> Floats,
    Optional<ListOperations.StandAlone<bool>> Flags,
    Optional<ListOperations.StandAlone<string>> Strings,
    Optional<ListOperations.StandAlone<NumberProvider>> Colors,
    IReadOnlyList<LootItemCondition> Conditions) : LootItemConditionalFunction(Conditions)
{
    private static readonly Codec<NumberProvider> ColorProviderCodec = new ColorNumberProviderCodec();

    public static readonly MapCodec<LootItemFunction> MAP_CODEC =
        RecordCodecBuilder.Of5<LootItemFunction, Optional<ListOperations.StandAlone<NumberProvider>>,
            Optional<ListOperations.StandAlone<bool>>, Optional<ListOperations.StandAlone<string>>,
            Optional<ListOperations.StandAlone<NumberProvider>>, IReadOnlyList<LootItemCondition>>(
            ListOperations.StandAloneCodec(NumberProviders.CODEC, int.MaxValue).OptionalFieldOf("floats")
                .ForGetter<LootItemFunction, Optional<ListOperations.StandAlone<NumberProvider>>>(
                    f => ((SetCustomModelDataFunction)f).Floats),
            ListOperations.StandAloneCodec(Codecs.Bool, int.MaxValue).OptionalFieldOf("flags")
                .ForGetter<LootItemFunction, Optional<ListOperations.StandAlone<bool>>>(
                    f => ((SetCustomModelDataFunction)f).Flags),
            ListOperations.StandAloneCodec(Codecs.String, int.MaxValue).OptionalFieldOf("strings")
                .ForGetter<LootItemFunction, Optional<ListOperations.StandAlone<string>>>(
                    f => ((SetCustomModelDataFunction)f).Strings),
            ListOperations.StandAloneCodec(ColorProviderCodec, int.MaxValue).OptionalFieldOf("colors")
                .ForGetter<LootItemFunction, Optional<ListOperations.StandAlone<NumberProvider>>>(
                    f => ((SetCustomModelDataFunction)f).Colors),
            LootItemConditions.TYPED_CODEC.ListOf().OptionalFieldOf("conditions", Array.Empty<LootItemCondition>())
                .ForGetter<LootItemFunction, IReadOnlyList<LootItemCondition>>(f => f.Conditions),
            (floats, flags, strings, colors, conditions) =>
                new SetCustomModelDataFunction(floats, flags, strings, colors, conditions));

    public override Identifier TypeId => Identifier.WithDefaultNamespace("set_custom_model_data");

    public override MapCodec<LootItemFunction> Codec() => MAP_CODEC;

    protected override ItemStack Run(ItemStack stack, LootContext context)
    {
        if (stack.IsEmpty()) return stack;
        var old = stack.Get<object>(DataComponents.CUSTOM_MODEL_DATA) as CustomModelData ?? CustomModelData.Empty;
        var floats = Floats.IsPresent
            ? Floats.Get().Operation.Apply(old.Floats,
                Floats.Get().Value.Select(provider => provider.GetFloat(context)).ToList(), int.MaxValue)
            : old.Floats;
        var flags = Flags.IsPresent
            ? Flags.Get().Operation.Apply(old.Flags, Flags.Get().Value, int.MaxValue)
            : old.Flags;
        var strings = Strings.IsPresent
            ? Strings.Get().Operation.Apply(old.Strings, Strings.Get().Value, int.MaxValue)
            : old.Strings;
        var colors = Colors.IsPresent
            ? Colors.Get().Operation.Apply(old.Colors,
                Colors.Get().Value.Select(provider => provider.GetInt(context)).ToList(), int.MaxValue)
            : old.Colors;
        stack.Set<object>(DataComponents.CUSTOM_MODEL_DATA, new CustomModelData(floats, flags, strings, colors));
        return stack;
    }
}

