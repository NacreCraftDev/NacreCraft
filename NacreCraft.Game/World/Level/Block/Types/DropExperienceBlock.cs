using NacreCraft.Codec;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Level.LevelGen;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Enchanting;
using NacreCraft.Game.World.Loot;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util;
using RegBlock = NacreCraft.Registry.Block;
using XpIntProvider = NacreCraft.Game.World.Level.LevelGen.IntProvider;

namespace NacreCraft.Game.World.Level.Block;

//DropExperienceBlock ore block that drops experience when broken by a player, maps to vanilla net.minecraft.world.level.block.DropExperienceBlock
//The experience range is passed by the registration in vanilla; the (string name) constructor maps the known vanilla ore names to their ranges
public class DropExperienceBlock : BlockBehaviour
{
    private readonly string _name;

    //XpRange experience range sampled when the block is broken, maps to vanilla xpRange
    public XpIntProvider XpRange { get; }

    //ExperienceCodec validates that the whole experience range lies in 0..10, maps to vanilla IntProviders.codec(0, 10)
    private static readonly Codec<XpIntProvider> ExperienceCodec =
        new RangeValidatedIntProviderCodec(IntProviders.Codec, 0, 10);

    //CODEC block type codec carrying the experience provider, maps to vanilla DropExperienceBlock.CODEC
    public static readonly MapCodec<RegBlock> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of2<DropExperienceBlock, XpIntProvider, BlockPropertiesUnit>(
            ExperienceCodec.FieldOf("experience").ForGetter<DropExperienceBlock, XpIntProvider>(b => b.XpRange),
            BlockCodecs.PropertiesField<DropExperienceBlock>(),
            (experience, _) => new DropExperienceBlock("drop_experience", experience)));

    public DropExperienceBlock(string name) : this(name, XpRangeFor(name)) { }

    public DropExperienceBlock(string name, XpIntProvider xpRange)
    {
        _name = name;
        XpRange = xpRange;
    }

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //DestroySpeed stone ore hardness 3, deepslate ore hardness 4.5, maps to vanilla strength
    public override float DestroySpeed => _name.StartsWith("deepslate_", StringComparison.Ordinal) ? 4.5f : 3.0f;

    //RequiresCorrectToolForDrops ores need a pickaxe to drop, maps to vanilla requiresCorrectToolForDrops
    public override bool RequiresCorrectToolForDrops => true;

    //PlayerDestroy drops experience after the player breaks the ore, maps to vanilla spawnAfterBreak
    //NC calls PlayerDestroy from the break flow, so the experience hook is attached there
    public override void PlayerDestroy(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state)
    {
        base.PlayerDestroy(level, player, pos, state);
        BlockExperienceDrops.TryDropExperience(level, pos, player.MainHandItem, XpRange);
    }

    //OnExplosionHit drops experience when a player-caused blast destroys the ore, maps to vanilla onExplosionHit's doDropExperienceHack
    public override void OnExplosionHit(BlockState state, ServerLevel level, BlockPos pos, Explosion explosion,
        Action<ItemStack, BlockPos> onHit)
    {
        if (state.Owner.IsAir || explosion.Interaction == BlockInteraction.TriggerBlock) return;
        base.OnExplosionHit(state, level, pos, explosion, onHit);
        if (explosion.IndirectSourceEntity is Player)
            BlockExperienceDrops.TryDropExperience(level, pos, ItemStack.Empty, XpRange);
    }

    //XpRangeFor maps the vanilla ore registry names to their experience ranges, maps to the ranges passed in vanilla Blocks.java
    private static XpIntProvider XpRangeFor(string name) => name switch
    {
        "coal_ore" or "deepslate_coal_ore" => UniformInt.Of(0, 2),
        "nether_gold_ore" => UniformInt.Of(0, 1),
        "lapis_ore" or "deepslate_lapis_ore" or "nether_quartz_ore" => UniformInt.Of(2, 5),
        "diamond_ore" or "deepslate_diamond_ore" or "emerald_ore" or "deepslate_emerald_ore" => UniformInt.Of(3, 7),
        _ => ConstantInt.Zero,
    };
}

//BlockExperienceDrops shared block experience helpers used by DropExperienceBlock and RedStoneOreBlock
//NC's BlockBehaviour has no spawnAfterBreak/tryDropExperience hooks; this supplies the vanilla popExperience flow
internal static class BlockExperienceDrops
{
    //PopExperience spawns an experience orb at the block center, maps to vanilla Block.popExperience
    //Honors the block_drops game rule the same way vanilla popExperience does
    public static void PopExperience(ServerLevel level, BlockPos pos, int amount)
    {
        if (amount <= 0) return;
        if (level.GameRules?.GetBool(GameRules.BlockDrops) == false) return;
        var orb = new ExperienceOrb(amount)
        {
            Pos = new Vec3(pos.X + 0.5, pos.Y + 0.5, pos.Z + 0.5),
        };
        level.AddEntity(orb);
    }

    //TryDropExperience samples the range and awards the resulting experience, maps to vanilla Block.tryDropExperience
    public static void TryDropExperience(ServerLevel level, BlockPos pos, ItemStack tool, XpIntProvider xpRange)
    {
        var experience = ProcessBlockExperience(level, tool, xpRange.Sample(level.Random));
        if (experience > 0) PopExperience(level, pos, experience);
    }

    //ProcessBlockExperience applies the block_experience enchantment effects of the tool, maps to EnchantmentHelper.processBlockExperience
    //Silk touch carries a set-to-zero block_experience effect, which is what suppresses ore experience with silk touch
    private static int ProcessBlockExperience(ServerLevel level, ItemStack tool, int amount)
    {
        if (tool.IsEmpty()) return amount;
        var modified = (float)amount;
        foreach (var (enchantmentHolder, enchantmentLevel) in EnchantmentHelper.GetEnchantmentsForCrafting(tool).EntrySet)
        {
            if (enchantmentHolder.Value is not NacreCraft.Game.World.Items.Enchanting.Enchantment enchantment) continue;
            if (enchantment.Effects.Get(EnchantmentEffectComponents.BLOCK_EXPERIENCE)
                is not IReadOnlyList<ConditionalEffect<NacreCraft.Registry.EnchantmentValueEffect>> effects) continue;
            foreach (var conditional in effects)
            {
                if (conditional.Requirements.IsPresent)
                {
                    var parameters = new LootParams.Builder(level)
                        .WithParameter(LootContextParams.Tool, tool)
                        .WithParameter(LootContextParams.EnchantmentLevel, enchantmentLevel)
                        .Create(LootContextParamSets.EnchantedItem);
                    var context = new LootContext.Builder(parameters)
                        .WithOptionalRandomSource(level.Random)
                        .Create();
                    if (!conditional.Requirements.Get().Test(context)) continue;
                }
                modified = conditional.Effect.Process(enchantmentLevel, level.Random, modified);
            }
        }
        return Mth.Floor(modified);
    }
}
