using NacreCraft.Game.Data;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Game.World.References;
using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Tags;

//BlockItemTagsProvider generates matching block and item tags from one set of paired ids, maps to vanilla BlockItemTagsProvider
public abstract class BlockItemTagsProvider
{
    private readonly Func<BlockItemTagId, CombinedAppender> _tagSupplier;

    protected BlockItemTagsProvider(Func<BlockItemTagId, CombinedAppender> tagSupplier) => _tagSupplier = tagSupplier;

    protected abstract void Run();

    protected CombinedAppender Tag(BlockItemTagId tag) => _tagSupplier(tag);

    //Run executes the provider body; called by VanillaBlockTagsProvider/VanillaItemTagsProvider
    public void Execute() => Run();

    public static CombinedAppender WrapForBlocks(TagAppender<Block> appender) => new BlockCombinedAppender(appender);

    public static CombinedAppender WrapForItems(TagAppender<Item> appender) => new ItemCombinedAppender(appender);

    public interface CombinedAppender
    {
        CombinedAppender AddAll(IEnumerable<BlockItemId> ids);

        CombinedAppender AddTag(BlockItemTagId id);

        CombinedAppender Add(params BlockItemId[] ids)
        {
            AddAll(ids);
            return this;
        }

        CombinedAppender AddAll(ColorCollection<BlockItemId> ids) => AddAll(ids.AsList());

        CombinedAppender AddAll(WeatheringCopperCollection<BlockItemId> ids) => AddAll(ids.AsList());
    }

    private sealed class BlockCombinedAppender(TagAppender<Block> appender) : CombinedAppender
    {
        public CombinedAppender AddAll(IEnumerable<BlockItemId> ids)
        {
            foreach (var id in ids) appender.Add(id.Block);
            return this;
        }

        public CombinedAppender AddTag(BlockItemTagId id)
        {
            appender.AddTag(id.Block);
            return this;
        }
    }

    private sealed class ItemCombinedAppender(TagAppender<Item> appender) : CombinedAppender
    {
        public CombinedAppender AddAll(IEnumerable<BlockItemId> ids)
        {
            foreach (var id in ids) appender.Add(id.Item);
            return this;
        }

        public CombinedAppender AddTag(BlockItemTagId id)
        {
            appender.AddTag(id.Item);
            return this;
        }
    }
}
