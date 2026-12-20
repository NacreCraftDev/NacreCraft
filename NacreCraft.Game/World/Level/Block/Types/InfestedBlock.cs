using NacreCraft.Codec;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Monster;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Enchanting;
using NacreCraft.Game.World.Level;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using RegBlock = NacreCraft.Registry.Block;

namespace NacreCraft.Game.World.Level.Block;

//InfestedBlock infested block, maps to vanilla net.minecraft.world.level.block.InfestedBlock
//A disguised host block that spawns a silverfish when broken by a player without silk touch; break time and resistance derive from the host
public class InfestedBlock : BlockBehaviour
{
    //Host paths with an infested counterpart in vanilla, maps to the map populated in InfestedBlock constructors
    private static readonly HashSet<string> CompatibleHostPaths = new(StringComparer.Ordinal)
    {
        "stone", "cobblestone", "stone_bricks", "mossy_stone_bricks",
        "cracked_stone_bricks", "chiseled_stone_bricks", "deepslate",
    };

    //BlockRefCodec resolves blocks by registry key, maps to BuiltInRegistries.BLOCK.byNameCodec
    private static readonly Codec<RegBlock> BlockRefCodec = BlockCodecs.BlockKeyCodec.ComapFlatMap(
        key => BuiltInRegistries.BLOCK.GetValue(key) is { } block
            ? DataResult<RegBlock>.Success(block)
            : DataResult<RegBlock>.Error(() => $"Unknown block: {key.Identifier}"),
        block => BuiltInRegistries.BLOCK.GetResourceKey(block)
            ?? ResourceKey<RegBlock>.Create(Registries.BLOCK, block.Id));

    //CODEC block type codec carrying the host block, maps to vanilla InfestedBlock.CODEC
    public static readonly MapCodec<RegBlock> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of2<InfestedBlock, RegBlock, BlockPropertiesUnit>(
            BlockRefCodec.FieldOf("host").ForGetter<InfestedBlock, RegBlock>(b => b.GetHostBlock()),
            BlockCodecs.PropertiesField<InfestedBlock>(),
            (host, _) => new InfestedBlock("infested", host)));

    private readonly string _name;
    private readonly string _hostPath;
    private readonly RegBlock? _hostBlock;

    public InfestedBlock(string name) : this(name, HostPathFor(name)) { }

    public InfestedBlock(string name, string hostPath)
    {
        _name = name;
        _hostPath = hostPath;
    }

    public InfestedBlock(string name, RegBlock hostBlock)
    {
        _name = name;
        _hostBlock = hostBlock;
        _hostPath = hostBlock.Id.Path;
    }

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //HostBlock the host block this infested block disguises as, maps to vanilla getHostBlock
    public RegBlock HostBlock => _hostBlock ?? Blocks.GetBlock(_hostPath);

    //GetHostBlock maps to vanilla getHostBlock
    public RegBlock GetHostBlock() => HostBlock;

    //DestroySpeed half the host's hardness, maps to vanilla constructor destroyTime(host / 2.0f)
    public override float DestroySpeed => HostDestroySpeed(_hostPath, HostBlock);

    //ExplosionResistance infested blocks resist 0.75, maps to vanilla constructor explosionResistance(0.75f)
    public override float ExplosionResistance => 0.75f;

    //HostPathFor derives the host registry path from the infested block name
    private static string HostPathFor(string name)
        => name.StartsWith("infested_", StringComparison.Ordinal) ? name["infested_".Length..] : name;

    //HostDestroySpeed reads the host hardness, with vanilla fallbacks for hosts whose classes are still placeholders
    private static float HostDestroySpeed(string hostPath, RegBlock host)
    {
        var vanilla = hostPath switch
        {
            "stone" => 1.5f,
            "cobblestone" => 2.0f,
            "stone_bricks" or "mossy_stone_bricks" or "cracked_stone_bricks" or "chiseled_stone_bricks" => 1.5f,
            "deepslate" => 3.0f,
            _ => -1f,
        };
        if (vanilla >= 0f) return vanilla / 2.0f;
        return host is BlockBehaviour behaviour ? behaviour.DestroySpeed / 2.0f : 0.75f;
    }

    //IsCompatibleHostBlock whether the given host state has an infested counterpart, maps to vanilla isCompatibleHostBlock
    public static bool IsCompatibleHostBlock(BlockState blockState)
        => CompatibleHostPaths.Contains(blockState.Owner.Id.Path);

    //InfestedStateByHost converts a host state into its infested state copying shared properties, maps to vanilla infestedStateByHost
    public static BlockState InfestedStateByHost(BlockState hostState)
    {
        var hostPath = hostState.Owner.Id.Path;
        if (!CompatibleHostPaths.Contains(hostPath)) return hostState;
        var infested = BuiltInRegistries.BLOCK.GetValue(
            Identifier.WithDefaultNamespace("infested_" + hostPath));
        if (infested is not BlockBehaviour behaviour) return hostState;
        return CopyProperties(hostState, behaviour.DefaultBlockState);
    }

    //HostStateByInfested converts an infested state back into the host state copying shared properties, maps to vanilla hostStateByInfested
    public BlockState HostStateByInfested(BlockState infestedState)
        => CopyProperties(infestedState, HostBlock.DefaultBlockState);

    //CopyProperties copies every property present on both states, maps to vanilla getNewStateWithProperties/copyProperty
    private static BlockState CopyProperties(BlockState source, BlockState target)
    {
        foreach (var entry in source.GetValues())
        {
            if (target.HasProperty(entry.Property))
                target = target.SetValue(entry.Property, entry.Value);
        }
        return target;
    }

    //SpawnInfestation creates one silverfish at the block center and plays its spawn animation, maps to vanilla spawnInfestation
    private static void SpawnInfestation(ServerLevel level, BlockPos pos)
    {
        if (EntityTypes.SILVERFISH.Create(level) is not Silverfish silverfish) return;
        silverfish.SnapTo(pos.X + 0.5, pos.Y, pos.Z + 0.5, 0.0f, 0.0f);
        level.AddEntity(silverfish);
        silverfish.BroadcastEntityEvent(EntityEvent.SILVERFISH_MERGE_ANIM);
    }

    //SpawnAfterBreak spawns a silverfish unless block drops are off or the tool carries silk touch, maps to vanilla spawnAfterBreak
    public virtual void SpawnAfterBreak(BlockState state, ServerLevel level, BlockPos pos, ItemStack tool)
    {
        if (level.GameRules?.GetBool(GameRules.BlockDrops) == false) return;
        if (PreventsInfestedSpawns(tool)) return;
        SpawnInfestation(level, pos);
    }

    //PreventsInfestedSpawns whether the tool carries the prevents_infested_spawns enchantment tag, maps to EnchantmentHelper.hasTag
    private static bool PreventsInfestedSpawns(ItemStack tool)
    {
        if (tool.IsEmpty()) return false;
        foreach (var enchantment in EnchantmentHelper.GetEnchantmentsForCrafting(tool).EntrySet.Keys)
        {
            if (enchantment.Is(EnchantmentTags.PREVENTS_INFESTED_SPAWNS)
                || enchantment.UnwrapKey()?.Identifier.Path == "silk_touch")
                return true;
        }
        return false;
    }

    //PlayerDestroy spawns the silverfish after a player breaks the block, maps to vanilla spawnAfterBreak via playerDestroy
    public override void PlayerDestroy(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state)
    {
        base.PlayerDestroy(level, player, pos, state);
        SpawnAfterBreak(state, level, pos, player.MainHandItem);
    }

    //OnExplosionHit spawns a silverfish when a blast destroys the block, maps to vanilla onExplosionHit spawnAfterBreak call
    public override void OnExplosionHit(BlockState state, ServerLevel level, BlockPos pos, Explosion explosion,
        Action<ItemStack, BlockPos> onHit)
    {
        if (state.Owner.IsAir || explosion.Interaction == BlockInteraction.TriggerBlock) return;
        var shouldSpawn = DropFromExplosion(explosion);
        base.OnExplosionHit(state, level, pos, explosion, onHit);
        if (shouldSpawn) SpawnAfterBreak(state, level, pos, ItemStack.Empty);
    }
}
