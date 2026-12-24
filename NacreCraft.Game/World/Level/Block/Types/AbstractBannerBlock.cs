using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Network.Chat;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//AbstractBannerBlock base of floor and wall banners, maps to vanilla net.minecraft.world.level.block.AbstractBannerBlock
//Carries the base dye color and the banner block entity holding pattern layers and custom name
public class AbstractBannerBlock : BaseEntityBlock
{
    private readonly DyeColor _color;

    public AbstractBannerBlock(string name) : this(name, ColorForName(name)) { }

    public AbstractBannerBlock(string name, DyeColor color) : base(name) => _color = color;

    //GetColor the banner base color, maps to vanilla getColor
    public DyeColor GetColor() => _color;

    //IsPossibleToRespawnInThis banners do not block respawning, maps to vanilla isPossibleToRespawnInThis
    public bool IsPossibleToRespawnInThis(BlockState state) => true;

    //NewBlockEntity banner block entity storing the base color, maps to vanilla newBlockEntity
    public override BlockEntity? NewBlockEntity(BlockPos pos, BlockState state) => new BannerEntity(pos, _color);

    //GetCloneItemStack copies the banner and its block entity components when picked, maps to vanilla getCloneItemStack
    public override ItemStack GetCloneItemStack(ServerLevel level, BlockPos pos, BlockState state)
        => level.GetBlockEntity<BannerEntity>(pos) is { } banner ? banner.GetItem() : new ItemStack(
            NacreCraft.Game.World.Items.Items.ItemForBlock(this)?.BuiltInRegistryHolder ?? throw new InvalidOperationException("Banner item missing"),
            1, DataComponentPatch.Empty);

    //ColorForName derives the dye color from the registry path prefix, white when no prefix matches
    public static DyeColor ColorForName(string blockName)
    {
        foreach (var color in DyeColor.Values)
            if (blockName.StartsWith(color.Name + "_", StringComparison.Ordinal)) return color;
        return DyeColor.White;
    }

    //BannerPatternLayer one banner pattern and its dye color, maps to the layer element of vanilla BannerPatternLayers
    public sealed record BannerPatternLayer(string Pattern, DyeColor Color);

    //BannerEntity banner block entity, maps to vanilla net.minecraft.world.level.block.entity.BannerBlockEntity
    public sealed class BannerEntity : BlockEntity
    {
        //MAX_PATTERNS maximum number of pattern layers a banner can carry, maps to vanilla MAX_PATTERNS
        public const int MaxPatterns = 6;

        private static readonly Component DefaultName = Component.Translatable("block.minecraft.banner");

        private readonly DyeColor _baseColor;
        private readonly List<BannerPatternLayer> _patterns = new();
        private Component? _customName;

        public BannerEntity(BlockPos pos, DyeColor baseColor)
            : this(BannerEntityType.Instance, pos, baseColor) { }

        private BannerEntity(BlockEntityType type, BlockPos pos, DyeColor baseColor) : base(type, pos)
            => _baseColor = baseColor;

        public DyeColor GetBaseColor() => _baseColor;

        public IReadOnlyList<BannerPatternLayer> GetPatterns() => _patterns;

        public void SetPatterns(IEnumerable<BannerPatternLayer> patterns)
        {
            _patterns.Clear();
            foreach (var pattern in patterns)
            {
                if (_patterns.Count >= MaxPatterns) break;
                _patterns.Add(pattern);
            }
            MarkUpdated();
        }

        public bool AddPattern(BannerPatternLayer pattern)
        {
            if (_patterns.Count >= MaxPatterns) return false;
            _patterns.Add(pattern);
            MarkUpdated();
            return true;
        }

        public Component GetName() => _customName ?? DefaultName;

        public Component? GetCustomName() => _customName;

        public void SetCustomName(Component? name)
        {
            _customName = name;
            MarkUpdated();
        }

        //GetItem builds the block item carrying this banner's block and stored components, maps to vanilla getItem
        public ItemStack GetItem()
        {
            var block = Level is ServerLevel level ? level.GetBlockState(Pos)?.Owner : null;
            var item = block is null ? null : NacreCraft.Game.World.Items.Items.ItemForBlock(block);
            if (item is null) return ItemStack.Empty;
            return new ItemStack(item.BuiltInRegistryHolder, 1, DataComponentPatch.FromMap(CollectComponents()));
        }

        protected override void ApplyImplicitComponents(DataComponentGetter components)
        {
            base.ApplyImplicitComponents(components);
            if (components.Get<object>(DataComponents.BANNER_PATTERNS) is BannerPatternLayers layers)
            {
                _patterns.Clear();
                foreach (var layer in layers.Layers)
                {
                    if (_patterns.Count >= MaxPatterns) break;
                    _patterns.Add(new BannerPatternLayer(layer.Pattern.ToString(), layer.Color));
                }
            }
            if (components.Get<object>(DataComponents.CUSTOM_NAME) is Component name) _customName = name;
        }

        protected override void CollectImplicitComponents(DataComponentMapBuilder components)
        {
            base.CollectImplicitComponents(components);
            var layers = new List<BannerPatternLayers.Layer>();
            foreach (var layer in _patterns)
            {
                var pattern = Identifier.TryParse(layer.Pattern) ?? Identifier.WithDefaultNamespace(layer.Pattern);
                layers.Add(new BannerPatternLayers.Layer(pattern, layer.Color));
            }
            components.Set(DataComponents.BANNER_PATTERNS, (object)new BannerPatternLayers(layers));
            if (_customName is not null)
                components.Set(DataComponents.CUSTOM_NAME, (object)_customName);
        }

        private void MarkUpdated() => Level?.BlockEntityChanged(Pos);

        public override void SaveAdditional(CompoundTag tag)
        {
            base.SaveAdditional(tag);
            if (_patterns.Count > 0)
            {
                var patterns = new ListTag();
                foreach (var layer in _patterns)
                {
                    var entry = new CompoundTag();
                    entry.PutString("pattern", layer.Pattern);
                    entry.PutString("color", layer.Color.Name);
                    patterns.Add(entry);
                }
                tag.Put("patterns", patterns);
            }
            if (_customName is not null)
            {
                var encoded = ComponentSerialization.Codec.EncodeStart(NbtOps.Instance, _customName);
                if (encoded.Result().IsPresent) tag.Put("CustomName", encoded.GetOrThrow());
            }
        }

        public override void LoadAdditional(CompoundTag tag)
        {
            base.LoadAdditional(tag);
            _patterns.Clear();
            if (tag.GetList("patterns") is { } patterns)
            {
                foreach (var element in patterns)
                {
                    if (element is not CompoundTag entry) continue;
                    if (entry.GetString("pattern")?.Value is not { } patternId) continue;
                    var colorName = entry.GetString("color")?.Value;
                    var color = DyeColor.White;
                    foreach (var candidate in DyeColor.Values)
                        if (string.Equals(candidate.Name, colorName, StringComparison.Ordinal))
                        {
                            color = candidate;
                            break;
                        }
                    _patterns.Add(new BannerPatternLayer(patternId, color));
                }
            }
            _customName = null;
            if (tag["CustomName"] is { } customNameTag)
            {
                var parsed = ComponentSerialization.Codec.Parse(NbtOps.Instance, customNameTag).Result();
                if (parsed.IsPresent) _customName = parsed.Get();
            }
        }
    }

    //BannerEntityType block entity type for banners, maps to vanilla BlockEntityTypes.BANNER
    public sealed class BannerEntityType : BlockEntityType
    {
        public static readonly BannerEntityType Instance = new();

        public override Identifier Id => Identifier.WithDefaultNamespace("banner");

        public override int RawId => 20;

        public override BlockEntity Create(BlockPos pos) => new BannerEntity(pos, DyeColor.White);
    }
}
