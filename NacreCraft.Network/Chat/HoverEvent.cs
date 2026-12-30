using NacreCraft.Codec;
using NacreCraft.Game.World.Items;
using NacreCraft.Network.Chat.Contents;
using NacreCraft.Registry;

namespace NacreCraft.Network.Chat;

//Hover event, maps to vanilla net.minecraft.network.chat.HoverEvent
//Extra content shown when the text is hovered: text, item info or entity info
public interface HoverEvent
{
    //CODEC hover event codec dispatched by the action field, maps to vanilla HoverEvent.CODEC
    public static readonly Codec<HoverEvent> CODEC = new HoverEventCodec();

    public Action EventAction { get; }

    //The action enum, maps to vanilla HoverEvent.Action
    public enum Action
    {
        ShowText,
        ShowItem,
        ShowEntity,
    }

    //EntityTooltipInfo entity tooltip payload, maps to vanilla HoverEvent.EntityTooltipInfo
    public sealed class EntityTooltipInfo : IEquatable<EntityTooltipInfo>
    {
        //CODEC entity tooltip codec, maps to vanilla EntityTooltipInfo.CODEC
        public static readonly MapCodec<EntityTooltipInfo> CODEC =
            RecordCodecBuilder.Of3<EntityTooltipInfo, Holder<EntityType<object>>, Guid, Optional<Component>>(
                HolderSetCodecs.EntityTypeRef.FieldOf("id").ForGetter((EntityTooltipInfo value) => value.Type),
                new LenientUuidCodec().FieldOf("uuid").ForGetter((EntityTooltipInfo value) => value.Uuid),
                ComponentSerialization.Codec.OptionalFieldOf("name")
                    .ForGetter((EntityTooltipInfo value) => Optional<Component>.OfNullable(value.Name)),
                (type, uuid, name) => new EntityTooltipInfo(type, uuid, name.IsPresent ? name.Get() : null));

        public Holder<EntityType<object>> Type { get; }
        public Guid Uuid { get; }
        public Component? Name { get; }

        private List<Component>? _linesCache;

        public EntityTooltipInfo(Holder<EntityType<object>> type, Guid uuid, Component? name = null)
        {
            Type = type;
            Uuid = uuid;
            Name = name;
        }

        //TooltipLines lazy tooltip text lines, maps to vanilla getTooltipLines
        public IReadOnlyList<Component> TooltipLines
        {
            get
            {
                if (_linesCache is null)
                {
                    _linesCache = new List<Component>();
                    if (Name is not null) _linesCache.Add(Name);
                    var id = Type.Value.Id;
                    _linesCache.Add(Component.Translatable("gui.entity_tooltip.type",
                        Component.Translatable($"entity.{id.Namespace}.{id.Path}")));
                    _linesCache.Add(Component.Literal(Uuid.ToString()));
                }
                return _linesCache;
            }
        }

        public bool Equals(EntityTooltipInfo? other)
            => other is not null && Type.Equals(other.Type) && Uuid == other.Uuid && Equals(Name, other.Name);

        public override bool Equals(object? obj) => obj is EntityTooltipInfo other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(Type, Uuid, Name);
    }

    //Show text, maps to vanilla HoverEvent.ShowText
    public sealed record ShowText(Component Value) : HoverEvent
    {
        //CODEC text hover codec, maps to vanilla ShowText.CODEC
        public static readonly MapCodec<ShowText> CODEC = RecordCodecBuilder.Of1<ShowText, Component>(
            ComponentSerialization.Codec.FieldOf("value").ForGetter((ShowText value) => value.Value),
            value => new ShowText(value));

        public Action EventAction => Action.ShowText;
    }

    //Show item, maps to vanilla HoverEvent.ShowItem
    public sealed record ShowItem(ItemStackTemplate Item) : HoverEvent
    {
        //CODEC item hover codec, maps to vanilla ShowItem.CODEC
        public static readonly MapCodec<ShowItem> CODEC =
            ItemStackTemplate.MAP_CODEC.Xmap<ItemStackTemplate, ShowItem>(item => new ShowItem(item), value => value.Item);

        public Action EventAction => Action.ShowItem;
    }

    //Show entity, maps to vanilla HoverEvent.ShowEntity
    public sealed record ShowEntity(EntityTooltipInfo Entity) : HoverEvent
    {
        //CODEC entity hover codec, maps to vanilla ShowEntity.CODEC
        public static readonly MapCodec<ShowEntity> CODEC =
            EntityTooltipInfo.CODEC.Xmap<EntityTooltipInfo, ShowEntity>(entity => new ShowEntity(entity), value => value.Entity);

        public Action EventAction => Action.ShowEntity;
    }
}

//HoverEventActions serialized names of hover actions, maps to vanilla HoverEvent.Action name codec
public static class HoverEventActions
{
    public static string GetSerializedName(this HoverEvent.Action action) => action switch
    {
        HoverEvent.Action.ShowText => "show_text",
        HoverEvent.Action.ShowItem => "show_item",
        HoverEvent.Action.ShowEntity => "show_entity",
        _ => throw new ArgumentOutOfRangeException(nameof(action))
    };

    public static HoverEvent.Action? TryParse(string name) => name switch
    {
        "show_text" => HoverEvent.Action.ShowText,
        "show_item" => HoverEvent.Action.ShowItem,
        "show_entity" => HoverEvent.Action.ShowEntity,
        _ => null
    };
}

//HoverEventCodec action-dispatched hover event codec, maps to vanilla HoverEvent.CODEC dispatch
internal sealed class HoverEventCodec : AbstractMapCodec<HoverEvent>
{
    private const string ActionField = "action";

    public override DataResult<HoverEvent> Decode<U>(DynamicOps<U> ops, MapLike<U> input)
    {
        var actionTag = input.Get(ActionField);
        if (!actionTag.IsPresent) return DataResult<HoverEvent>.Error(() => $"Missing key {ActionField}");
        var actionText = ops.GetStringValue(actionTag.Get());
        if (!actionText.Result().IsPresent) return DataResult<HoverEvent>.Error(() => "Hover action must be a string");
        var action = HoverEventActions.TryParse(actionText.GetOrThrow());
        if (action is null) return DataResult<HoverEvent>.Error(() => $"Unknown hover action {actionText.GetOrThrow()}");
        return action.Value switch
        {
            HoverEvent.Action.ShowText => HoverEvent.ShowText.CODEC.Decode(ops, input).Map<HoverEvent>(value => value),
            HoverEvent.Action.ShowItem => HoverEvent.ShowItem.CODEC.Decode(ops, input).Map<HoverEvent>(value => value),
            HoverEvent.Action.ShowEntity => HoverEvent.ShowEntity.CODEC.Decode(ops, input).Map<HoverEvent>(value => value),
            _ => DataResult<HoverEvent>.Error(() => $"Unknown hover action {actionText.GetOrThrow()}")
        };
    }

    public override RecordBuilder<U> EncodeTo<U>(DynamicOps<U> ops, HoverEvent value, RecordBuilder<U> builder)
    {
        switch (value)
        {
            case HoverEvent.ShowText showText:
                HoverEvent.ShowText.CODEC.EncodeTo(ops, showText, builder);
                break;
            case HoverEvent.ShowItem showItem:
                HoverEvent.ShowItem.CODEC.EncodeTo(ops, showItem, builder);
                break;
            case HoverEvent.ShowEntity showEntity:
                HoverEvent.ShowEntity.CODEC.EncodeTo(ops, showEntity, builder);
                break;
            default:
                throw new InvalidOperationException($"Unsupported hover event type {value.GetType().Name}");
        }
        builder.Add(ActionField, ops.CreateString(value.EventAction.GetSerializedName()));
        return builder;
    }
}

//LenientUuidCodec accepts either a UUID string or the four-int array form, maps to vanilla UUIDUtil.LENIENT_CODEC
internal sealed class LenientUuidCodec : ScalarCodec<Guid>
{
    public override DataResult<Guid> Parse<U>(DynamicOps<U> ops, U input)
    {
        var text = ops.GetStringValue(input);
        if (text.Result().IsPresent && Guid.TryParse(text.GetOrThrow(), out var parsed))
            return DataResult<Guid>.Success(parsed);
        var stream = ops.GetStream(input);
        if (!stream.Result().IsPresent)
            return DataResult<Guid>.Error(() => "UUID must be a string or an int array");
        var ints = new List<int>();
        foreach (var element in stream.GetOrThrow())
        {
            var number = ops.GetNumberValue(element);
            if (!number.Result().IsPresent) return DataResult<Guid>.Error(() => "UUID int array contains a non-number");
            ints.Add((int)number.GetOrThrow());
        }
        var uuid = UuidUtil.FromInts(ints);
        return uuid is { } value
            ? DataResult<Guid>.Success(value)
            : DataResult<Guid>.Error(() => "UUID int array must have four entries");
    }

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, Guid value)
        => DataResult<U>.Success(ops.CreateIntList(UuidUtil.ToInts(value)));
}
