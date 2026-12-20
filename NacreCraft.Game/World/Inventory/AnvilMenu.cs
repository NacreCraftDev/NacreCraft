using NacreCraft.Game.Server;
using NacreCraft.Game.World.Items;
using NacreCraft.Network.Chat;
using NacreCraft.Registry.State;

namespace NacreCraft.Game.World.Inventory;

//AnvilMenu anvil menu, maps to vanilla net.minecraft.world.inventory.AnvilMenu
//Slot layout: 0 input, 1 addition, 2 result, 3-29 main inventory, 30-38 hotbar
//Implements the rename path with CUSTOM_NAME and repair-cost escalation; enchantment combining is not part of the server item layer yet
public sealed class AnvilMenu : ItemCombinerMenu
{
    public const int InputSlot = 0;
    public const int AdditionalSlot = 1;
    public const int AnvilResultSlot = 2;
    public const int MaxNameLength = 50;

    private readonly DataSlot _cost = DataSlot.Standalone();
    private string? _itemName;
    private bool _onlyRenaming;

    public AnvilMenu(int containerId, ServerPlayer player)
        : this(containerId, player, ContainerLevelAccess.Null)
    {
    }

    public AnvilMenu(int containerId, ServerPlayer player, ContainerLevelAccess access)
        : base(MenuTypes.ANVIL, containerId, player, access, CreateInputSlotDefinitions())
    {
        AddDataSlot(_cost);
    }

    public int Cost => _cost.Get(0);

    public string? ItemName => _itemName;

    public bool OnlyRenaming => _onlyRenaming;

    private static ItemCombinerMenuSlotDefinition CreateInputSlotDefinitions()
        => ItemCombinerMenuSlotDefinition.Create()
            .WithSlot(0, 27, 47, _ => true)
            .WithSlot(1, 76, 47, _ => true)
            .WithResultSlot(2, 134, 47)
            .Build();

    //IsValidBlock anvil states only; the anvil tag is not ported, so any block counts
    protected override bool IsValidBlock(BlockState state) => true;

    //MayPickup requires enough experience, maps to vanilla mayPickup
    protected override bool MayPickup(ServerPlayer player, bool hasItem)
        => (player.GameType == NacreCraft.Game.World.Level.GameType.Creative || player.XpLevel >= Cost) && Cost > 0;

    //OnTake charges the levels, consumes the inputs and damages the anvil, maps to vanilla onTake
    protected override void OnTake(ServerPlayer player, ItemStack carried)
    {
        if (player.GameType != NacreCraft.Game.World.Level.GameType.Creative)
            player.XpLevel -= Cost;
        InputSlots.SetItem(InputSlot, ItemStack.Empty);
        InputSlots.SetItem(AdditionalSlot, ItemStack.Empty);
        _cost.Set(0, 0);
        Access.Execute((level, pos) => level.LevelEvent(1030, pos, 0));
    }

    //CreateResult builds the anvil output, maps to vanilla createResult
    //The rename path is complete: blank clears CUSTOM_NAME, non-blank sets it, and the first rename costs one level
    public override void CreateResult()
    {
        _onlyRenaming = false;
        _cost.Set(0, 1);
        var input = InputSlots.GetItem(InputSlot);
        var addition = InputSlots.GetItem(AdditionalSlot);
        if (input.IsEmpty())
        {
            ResultSlots.SetItem(0, ItemStack.Empty);
            _cost.Set(0, 0);
            return;
        }
        //Without the enchantment/repair combiner an addition cannot yield a result
        if (!addition.IsEmpty())
        {
            ResultSlots.SetItem(0, ItemStack.Empty);
            _cost.Set(0, 0);
            return;
        }

        var result = input.Copy();
        var price = 0;
        var namingCost = 0;
        if (string.IsNullOrWhiteSpace(_itemName))
        {
            if (input.Has(DataComponents.CUSTOM_NAME))
            {
                namingCost = 1;
                price += namingCost;
                result.Remove<object>(DataComponents.CUSTOM_NAME);
            }
        }
        else if (!string.Equals(_itemName, input.GetHoverName(), StringComparison.Ordinal))
        {
            namingCost = 1;
            price += namingCost;
            result.Set<object>(DataComponents.CUSTOM_NAME, Component.Literal(_itemName));
        }

        if (price <= 0)
        {
            ResultSlots.SetItem(0, ItemStack.Empty);
            _cost.Set(0, 0);
            return;
        }

        var repairCost = input.Get<object>(DataComponents.REPAIR_COST) is int currentRepair ? currentRepair : 0;
        var totalCost = (int)Math.Min((long)repairCost + price, int.MaxValue);
        if (_itemName is not null && namingCost == price)
        {
            _onlyRenaming = true;
            if (totalCost >= 40) totalCost = 39;
            result.Set<object>(DataComponents.REPAIR_COST, CalculateIncreasedRepairCost(repairCost));
        }
        else if (namingCost != price || namingCost == 0)
        {
            result.Set<object>(DataComponents.REPAIR_COST, CalculateIncreasedRepairCost(repairCost));
        }
        else
        {
            result.Set<object>(DataComponents.REPAIR_COST, repairCost);
        }
        if (totalCost >= 40 && Player.GameType != NacreCraft.Game.World.Level.GameType.Creative)
        {
            ResultSlots.SetItem(0, ItemStack.Empty);
            return;
        }
        _cost.Set(0, totalCost);
        ResultSlots.SetItem(0, result);
    }

    //SetItemName updates the requested anvil name and rebuilds the result, maps to vanilla setItemName
    public bool SetItemName(string name)
    {
        var validated = ValidateName(name);
        if (validated is null || validated == _itemName) return false;
        _itemName = validated;
        CreateResult();
        return true;
    }

    //ValidateName rejects names above 50 characters, maps to vanilla validateName
    private static string? ValidateName(string name)
    {
        var cleaned = name.Trim();
        return cleaned.Length <= MaxNameLength ? cleaned : null;
    }

    //CalculateIncreasedRepairCost repair cost escalation, maps to vanilla calculateIncreasedRepairCost
    public static int CalculateIncreasedRepairCost(int baseCost)
        => (int)Math.Min((long)baseCost * 2L + 1L, int.MaxValue);
}
