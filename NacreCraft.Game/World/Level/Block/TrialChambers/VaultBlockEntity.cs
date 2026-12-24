using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Level.Block.Dispenser;
using NacreCraft.Game.World.Loot;
using NacreCraft.Game.World.Particle;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util;
using NacreCraft.Util.Random;
using LootTableType = NacreCraft.Game.World.Loot.LootTable;
using VaultState = NacreCraft.Registry.Enums.VaultState;

namespace NacreCraft.Game.World.Level.Block;

//VaultBlockEntity vault block entity, maps to vanilla net.minecraft.world.level.block.entity.VaultBlockEntity
public sealed class VaultBlockEntity : BlockEntity
{
    private readonly VaultServerData _serverData = new();
    private readonly VaultSharedData _sharedData = new();
    private readonly VaultClientData _clientData = new();
    private VaultConfig _config = VaultConfig.DEFAULT;

    public VaultBlockEntity(BlockPos pos) : base(BlockEntityTypes.VAULT, pos) { }

    public override CompoundTag GetUpdateTag()
    {
        var tag = new CompoundTag();
        var sharedTag = new CompoundTag();
        _sharedData.Save(sharedTag);
        tag.Put(VaultSharedData.TagName, sharedTag);
        return tag;
    }

    public override void SaveAdditional(CompoundTag tag)
    {
        base.SaveAdditional(tag);
        var configTag = new CompoundTag();
        _config.Write(configTag);
        tag.Put(VaultConfig.TagName, configTag);
        var sharedTag = new CompoundTag();
        _sharedData.Save(sharedTag);
        tag.Put(VaultSharedData.TagName, sharedTag);
        var serverTag = new CompoundTag();
        _serverData.Save(serverTag);
        tag.Put(VaultServerData.TagName, serverTag);
    }

    public override void LoadAdditional(CompoundTag tag)
    {
        base.LoadAdditional(tag);
        if (tag.GetCompound(VaultServerData.TagName) is { } serverTag) _serverData.Load(serverTag);
        _config = tag.GetCompound(VaultConfig.TagName) is { } configTag
            ? VaultConfig.Read(configTag)
            : VaultConfig.DEFAULT;
        if (tag.GetCompound(VaultSharedData.TagName) is { } sharedTag) _sharedData.Load(sharedTag);
    }

    public VaultServerData GetServerData() => _serverData;

    public VaultSharedData GetSharedData() => _sharedData;

    public VaultClientData GetClientData() => _clientData;

    public VaultConfig GetConfig() => _config;

    public void SetConfig(VaultConfig config) => _config = config;

    public VaultState GetState()
    {
        if (Level is null) return VaultState.inactive;
        var state = Level.GetBlockState(Pos);
        return state is { } blockState && blockState.Owner is VaultBlock
            ? blockState.GetValue(VaultBlock.StateProperty)
            : VaultState.inactive;
    }

    public override void Tick()
    {
        if (Level is not ServerLevel level) return;
        var state = level.GetBlockState(Pos);
        if (state is not { } blockState || blockState.Owner is not VaultBlock) return;
        Server.Tick(level, Pos, blockState, _config, _serverData, _sharedData);
    }

    //Server server-side vault state machine and key insertion, maps to vanilla VaultBlockEntity.Server
    public static class Server
    {
        public const int UnlockingDelayTicks = 14;
        public const int DisplayCycleTickRate = 20;
        public const int InsertFailSoundBufferTicks = 15;

        public static void Tick(ServerLevel serverLevel, BlockPos pos, BlockState blockState, VaultConfig config,
            VaultServerData serverData, VaultSharedData sharedData)
        {
            var currentState = blockState.GetValue(VaultBlock.StateProperty);
            if (ShouldCycleDisplayItem(serverLevel.GameTime, currentState))
                CycleDisplayItemFromLootTable(serverLevel, currentState, config, sharedData, pos);

            if (serverLevel.GameTime >= serverData.StateUpdatingResumesAt)
            {
                var nextState = currentState.TickAndGetNext(serverLevel, pos, config, serverData, sharedData);
                if (currentState != nextState)
                {
                    var nextBlockState = blockState.SetValue(VaultBlock.StateProperty, nextState);
                    SetVaultState(serverLevel, pos, blockState, nextBlockState, config, sharedData);
                }
            }

            if (!serverData.IsDirty && !sharedData.IsDirty) return;
            if (sharedData.IsDirty) serverLevel.BlockEntityChanged(pos);
            serverData.IsDirty = false;
            sharedData.IsDirty = false;
        }

        public static void TryInsertKey(ServerLevel serverLevel, BlockPos pos, BlockState blockState,
            VaultConfig config, VaultServerData serverData, VaultSharedData sharedData, Player player,
            ItemStack stackToInsert)
        {
            var vaultState = blockState.GetValue(VaultBlock.StateProperty);
            if (!CanEjectReward(config, vaultState)) return;
            if (!IsValidToInsert(config, stackToInsert))
            {
                PlayInsertFailSound(serverLevel, serverData, pos, SoundEvents.VaultInsertItemFail);
                return;
            }
            if (serverData.HasRewardedPlayer(player))
            {
                PlayInsertFailSound(serverLevel, serverData, pos, SoundEvents.VaultRejectRewardedPlayer);
                return;
            }
            var itemsToEject = ResolveItemsToEject(serverLevel, config, pos, player, stackToInsert);
            if (itemsToEject.Count == 0) return;

            if (player is ServerPlayer serverPlayer)
                serverPlayer.AwardStat(NacreCraft.Game.Stats.Stats.ItemUsed.Get(stackToInsert.GetItem()));
            stackToInsert.Consume(config.KeyItem.GetCount(), player);
            Unlock(serverLevel, blockState, pos, config, serverData, sharedData, itemsToEject);
            serverData.AddToRewardedPlayers(player);
            sharedData.UpdateConnectedPlayersWithinRange(serverLevel, pos, serverData, config,
                config.DeactivationRange);
        }

        private static void SetVaultState(ServerLevel serverLevel, BlockPos pos, BlockState currentBlockState,
            BlockState newBlockState, VaultConfig config, VaultSharedData sharedData)
        {
            var currentVaultState = currentBlockState.GetValue(VaultBlock.StateProperty);
            var newVaultState = newBlockState.GetValue(VaultBlock.StateProperty);
            serverLevel.SetBlock(pos, newBlockState, 3);
            currentVaultState.OnTransition(serverLevel, pos, newVaultState, config, sharedData,
                newBlockState.GetValue(VaultBlock.OminousProperty));
        }

        public static void CycleDisplayItemFromLootTable(ServerLevel serverLevel, VaultState vaultState,
            VaultConfig config, VaultSharedData sharedData, BlockPos pos)
        {
            if (!CanEjectReward(config, vaultState))
            {
                sharedData.SetDisplayItem(ItemStack.Empty);
                return;
            }
            var lootTable = config.OverrideLootTableToDisplay.IsPresent
                ? config.OverrideLootTableToDisplay.Get()
                : config.LootTable;
            sharedData.SetDisplayItem(GetRandomDisplayItemFromLootTable(serverLevel, pos, lootTable));
        }

        public static ItemStack GetRandomDisplayItemFromLootTable(ServerLevel serverLevel, BlockPos pos,
            ResourceKey<LootTableType> lootTableId)
        {
            var lootTable = LootTables.Active.Get(lootTableId.Identifier);
            if (lootTable is null) return ItemStack.Empty;
            var parameters = new LootParams.Builder(serverLevel)
                .WithParameter(LootContextParams.Origin, Vec3.AtCenterOf(pos))
                .Create(LootContextParamSets.Vault);
            var randomItems = lootTable.GetRandomItems(parameters);
            if (randomItems.Count == 0) return ItemStack.Empty;
            return randomItems[serverLevel.Random.NextInt(randomItems.Count)];
        }

        private static void Unlock(ServerLevel serverLevel, BlockState blockState, BlockPos pos, VaultConfig config,
            VaultServerData serverData, VaultSharedData sharedData, IReadOnlyList<ItemStack> itemsToEject)
        {
            serverData.SetItemsToEject(itemsToEject);
            sharedData.SetDisplayItem(serverData.GetNextItemToEject());
            serverData.PauseStateUpdatingUntil(serverLevel.GameTime + UnlockingDelayTicks);
            SetVaultState(serverLevel, pos, blockState,
                blockState.SetValue(VaultBlock.StateProperty, VaultState.unlocking), config, sharedData);
        }

        private static IReadOnlyList<ItemStack> ResolveItemsToEject(ServerLevel serverLevel, VaultConfig config,
            BlockPos pos, Player player, ItemStack insertedStack)
        {
            var lootTable = LootTables.Active.Get(config.LootTable.Identifier);
            if (lootTable is null) return Array.Empty<ItemStack>();
            var parameters = new LootParams.Builder(serverLevel)
                .WithParameter(LootContextParams.Origin, Vec3.AtCenterOf(pos))
                .WithLuck(player.GetLuck())
                .WithParameter(LootContextParams.ThisEntity, player)
                .WithParameter(LootContextParams.Tool, insertedStack)
                .Create(LootContextParamSets.Vault);
            return lootTable.GetRandomItems(parameters);
        }

        public static bool CanEjectReward(VaultConfig config, VaultState vaultState)
            => !config.KeyItem.IsEmpty() && vaultState != VaultState.inactive;

        public static bool IsValidToInsert(VaultConfig config, ItemStack stackToInsert)
            => !stackToInsert.IsEmpty()
               && stackToInsert.IsSameItemAndComponentsAs(config.KeyItem)
               && stackToInsert.GetCount() >= config.KeyItem.GetCount();

        public static bool ShouldCycleDisplayItem(long gameTime, VaultState vaultState)
            => gameTime % DisplayCycleTickRate == 0 && vaultState == VaultState.active;

        private static void PlayInsertFailSound(ServerLevel serverLevel, VaultServerData serverData, BlockPos pos,
            SoundEvent sound)
        {
            if (serverLevel.GameTime < serverData.GetLastInsertFailTimestamp() + InsertFailSoundBufferTicks) return;
            serverLevel.PlaySound(sound, SoundSource.Blocks, pos, 1.0f, 1.0f);
            serverData.SetLastInsertFailTimestamp(serverLevel.GameTime);
        }

        public static void EjectResultItem(ServerLevel serverLevel, BlockPos pos, ItemStack itemToEject,
            float ejectionSoundProgress)
        {
            DefaultDispenseItemBehavior.SpawnItem(serverLevel, itemToEject, 2, Direction.Up,
                Vec3.AtBottomCenterOf(pos).Add(0.0, 1.2, 0.0));
            serverLevel.LevelEvent(LevelEvent.AnimationVaultEjectItem, pos, 0);
            serverLevel.PlaySound(SoundEvents.VaultEjectItem, SoundSource.Blocks, pos, 1.0f,
                0.8f + 0.4f * ejectionSoundProgress);
        }
    }

    //Client client-side vault particles, spin and ambient sound helpers, maps to vanilla VaultBlockEntity.Client
    public static class Client
    {
        public const int ParticleTickRate = 20;
        public const float IdleParticleChance = 0.5f;
        public const float AmbientSoundChance = 0.02f;
        public const int ActivationParticleCount = 20;
        public const int DeactivationParticleCount = 20;

        public static void Tick(ServerLevel level, BlockPos pos, BlockState blockState, VaultClientData clientData,
            VaultSharedData sharedData)
        {
            clientData.UpdateDisplayItemSpin();
            if (level.GameTime % ParticleTickRate == 0)
                EmitConnectionParticlesForNearbyPlayers(level, pos, blockState, sharedData);
            EmitIdleParticles(level, pos, sharedData,
                blockState.GetValue(VaultBlock.OminousProperty) ? ParticleTypes.SoulFireFlame : ParticleTypes.SmallFlame);
            PlayIdleSounds(level, pos, sharedData);
        }

        public static void EmitActivationParticles(ServerLevel level, BlockPos pos, BlockState blockState,
            VaultSharedData sharedData, SimpleParticleType flameParticle)
        {
            EmitConnectionParticlesForNearbyPlayers(level, pos, blockState, sharedData);
            var random = level.Random;
            var center = Vec3.AtCenterOf(pos);
            level.SendParticles(ParticleTypes.Smoke.Options, center, new Vec3(0.8, 0.5, 0.8), 0.0f,
                ActivationParticleCount);
            level.SendParticles(flameParticle.Options, center, new Vec3(0.8, 0.5, 0.8), 0.0f, ActivationParticleCount);
        }

        public static void EmitDeactivationParticles(ServerLevel level, BlockPos pos, SimpleParticleType flameParticle)
        {
            var center = Vec3.AtCenterOf(pos);
            level.SendParticles(flameParticle.Options, center, new Vec3(0.1, 0.1, 0.1), 0.02f,
                DeactivationParticleCount);
        }

        private static void EmitIdleParticles(ServerLevel level, BlockPos pos, VaultSharedData sharedData,
            SimpleParticleType flameParticle)
        {
            var random = level.Random;
            if (random.NextFloat() > IdleParticleChance) return;
            var particlePos = RandomPosInsideCage(pos, random);
            level.SendParticles(ParticleTypes.Smoke.Options, particlePos, Vec3.Zero, 0.0f, 1);
            if (ShouldDisplayActiveEffects(sharedData))
                level.SendParticles(flameParticle.Options, particlePos, Vec3.Zero, 0.0f, 1);
        }

        private static void EmitConnectionParticlesForPlayer(ServerLevel level, Vec3 flyTowards, Player player)
        {
            var random = level.Random;
            var target = player.Pos.Add(0.0, player.Height / 2.0, 0.0);
            var direction = target.Subtract(flyTowards);
            var particleCount = 2 + random.NextInt(4);
            for (var i = 0; i < particleCount; i++)
            {
                var randomDirection = OffsetRandom(direction, random, 1.0f);
                level.SendParticles(ParticleTypes.VaultConnection.Options, flyTowards,
                    randomDirection, 0.0f, 1);
            }
        }

        private static void EmitConnectionParticlesForNearbyPlayers(ServerLevel level, BlockPos pos,
            BlockState blockState, VaultSharedData sharedData)
        {
            if (!sharedData.HasConnectedPlayers) return;
            var facing = blockState.GetValue(VaultBlock.FacingProperty).ToPrimitive();
            var keyholePos = KeyholePos(pos, facing);
            foreach (var playerId in sharedData.ConnectedPlayers)
            {
                if (level.GetEntity(playerId) is not Player player) continue;
                var distanceSqr = Vec3.AtCenterOf(player.BlockPosition()).DistanceToSqr(Vec3.AtCenterOf(pos));
                if (distanceSqr > Mth.Square(sharedData.ConnectedParticlesRange)) continue;
                EmitConnectionParticlesForPlayer(level, keyholePos, player);
            }
        }

        private static void PlayIdleSounds(ServerLevel level, BlockPos pos, VaultSharedData sharedData)
        {
            if (!ShouldDisplayActiveEffects(sharedData)) return;
            var random = level.Random;
            if (random.NextFloat() > AmbientSoundChance) return;
            level.PlaySound(SoundEvents.VaultAmbient, SoundSource.Blocks, pos,
                random.NextFloat() * 0.25f + 0.75f, random.NextFloat() + 0.5f);
        }

        public static bool ShouldDisplayActiveEffects(VaultSharedData sharedData) => sharedData.HasDisplayItem;

        private static Vec3 RandomPosCenterOfCage(BlockPos blockPos, RandomSource random)
            => new(blockPos.X + Mth.NextDouble(random, 0.4, 0.6),
                blockPos.Y + Mth.NextDouble(random, 0.4, 0.6),
                blockPos.Z + Mth.NextDouble(random, 0.4, 0.6));

        private static Vec3 RandomPosInsideCage(BlockPos blockPos, RandomSource random)
            => new(blockPos.X + Mth.NextDouble(random, 0.1, 0.9),
                blockPos.Y + Mth.NextDouble(random, 0.25, 0.75),
                blockPos.Z + Mth.NextDouble(random, 0.1, 0.9));

        private static Vec3 KeyholePos(BlockPos blockPos, Direction blockFacing)
            => Vec3.AtBottomCenterOf(blockPos).Add(blockFacing.StepX * 0.5, 1.75, blockFacing.StepZ * 0.5);

        private static Vec3 OffsetRandom(Vec3 direction, RandomSource random, float radius)
            => new(
                direction.X + (random.NextFloat() * 2.0f - 1.0f) * radius,
                direction.Y + (random.NextFloat() * 2.0f - 1.0f) * radius,
                direction.Z + (random.NextFloat() * 2.0f - 1.0f) * radius);
    }
}
