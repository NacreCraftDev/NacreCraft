using NacreCraft.Game.World.Level.Block.Dispenser;
using NacreCraft.Game.World.Loot;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Game.World.Particle;
using NacreCraft.Game.Server;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Util;
using NacreCraft.Util.Random;
using VaultState = NacreCraft.Registry.Enums.VaultState;

namespace NacreCraft.Game.World.Level.Block;

//VaultStateExtensions state machine and transition effects for the registry VaultState enum, maps to vanilla VaultState
public static class VaultStateExtensions
{
    public const int UpdateConnectedPlayersTickRate = 20;
    public const int DelayBetweenEjectionsTicks = 20;
    public const int DelayAfterLastEjectionTicks = 20;
    public const int DelayBeforeFirstEjectionTicks = 20;

    public static int LightLevel(this VaultState state)
        => state == VaultState.inactive ? 6 : 12;

    public static VaultState TickAndGetNext(this VaultState state, ServerLevel serverLevel, BlockPos pos,
        VaultConfig config, VaultServerData serverData, VaultSharedData sharedData)
    {
        switch (state)
        {
            case VaultState.inactive:
                return UpdateStateForConnectedPlayers(serverLevel, pos, config, serverData, sharedData,
                    config.ActivationRange);

            case VaultState.active:
                return UpdateStateForConnectedPlayers(serverLevel, pos, config, serverData, sharedData,
                    config.DeactivationRange);

            case VaultState.unlocking:
                serverData.PauseStateUpdatingUntil(serverLevel.GameTime + DelayBetweenEjectionsTicks);
                return VaultState.ejecting;

            case VaultState.ejecting:
                if (serverData.GetItemsToEject().Count == 0)
                {
                    serverData.MarkEjectionFinished();
                    return UpdateStateForConnectedPlayers(serverLevel, pos, config, serverData, sharedData,
                        config.DeactivationRange);
                }
                var ejectionSoundProgress = serverData.EjectionProgress();
                var itemToEject = serverData.PopNextItemToEject();
                VaultBlockEntity.Server.EjectResultItem(serverLevel, pos, itemToEject, ejectionSoundProgress);
                sharedData.SetDisplayItem(serverData.GetNextItemToEject());
                var isLastEjection = serverData.GetItemsToEject().Count == 0;
                serverData.PauseStateUpdatingUntil(serverLevel.GameTime
                    + (isLastEjection ? DelayAfterLastEjectionTicks : DelayBetweenEjectionsTicks));
                return VaultState.ejecting;

            default:
                throw new ArgumentOutOfRangeException(nameof(state), state, null);
        }
    }

    private static VaultState UpdateStateForConnectedPlayers(ServerLevel level, BlockPos pos, VaultConfig config,
        VaultServerData serverData, VaultSharedData sharedData, double range)
    {
        sharedData.UpdateConnectedPlayersWithinRange(level, pos, serverData, config, range);
        serverData.PauseStateUpdatingUntil(level.GameTime + UpdateConnectedPlayersTickRate);
        return sharedData.HasConnectedPlayers ? VaultState.active : VaultState.inactive;
    }

    public static void OnTransition(this VaultState from, ServerLevel level, BlockPos pos, VaultState to,
        VaultConfig config, VaultSharedData sharedData, bool isOminous)
    {
        OnExit(from, level, pos, config, sharedData);
        OnEnter(to, level, pos, config, sharedData, isOminous);
    }

    private static void OnEnter(VaultState state, ServerLevel level, BlockPos pos, VaultConfig config,
        VaultSharedData sharedData, bool isOminous)
    {
        switch (state)
        {
            case VaultState.inactive:
                sharedData.SetDisplayItem(NacreCraft.Game.World.Items.ItemStack.Empty);
                level.LevelEvent(LevelEvent.AnimationVaultDeactivate, pos, isOminous ? 1 : 0);
                break;

            case VaultState.active:
                if (!sharedData.HasDisplayItem)
                    VaultBlockEntity.Server.CycleDisplayItemFromLootTable(level, state, config, sharedData, pos);
                level.LevelEvent(LevelEvent.AnimationVaultActivate, pos, isOminous ? 1 : 0);
                break;

            case VaultState.unlocking:
                level.PlaySound(SoundEvents.VaultInsertItem, SoundSource.Blocks, pos, 1.0f, 1.0f);
                break;

            case VaultState.ejecting:
                level.PlaySound(SoundEvents.VaultOpenShutter, SoundSource.Blocks, pos, 1.0f, 1.0f);
                break;
        }
    }

    private static void OnExit(VaultState state, ServerLevel level, BlockPos pos, VaultConfig config,
        VaultSharedData sharedData)
    {
        if (state == VaultState.ejecting)
            level.PlaySound(SoundEvents.VaultCloseShutter, SoundSource.Blocks, pos, 1.0f, 1.0f);
    }
}
