using HarmonyLib;
using Il2CppScheduleOne;
using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.ItemFramework;
using Il2CppScheduleOne.Money;
using Il2CppScheduleOne.UI.Items;
using UnityEngine;

namespace DealerLogistics;

/// <summary>
/// Moving cash by hand while a vault is open. The game never picks up more than $1,000, and fills a
/// stack up to $1,000: on one that holds more, the room left is negative and cash comes out instead.
/// </summary>
internal static class VaultDrag
{
    private const float GameLimit = 1000f, RightClick = 100f;

    private static CashInstance? CashOf(ItemSlot? slot) => slot?.ItemInstance?.TryCast<CashInstance>();

    /// <summary>Left click takes the whole stack. The right click, $100, is left to the game.</summary>
    public static void Grabbed(ItemUIManager ui)
    {
        if (!VaultMenu.IsOpen || ui.draggedSlot == null || ui.draggedCashAmount < GameLimit) return;
        var cash = CashOf(ui.draggedSlot.assignedSlot);
        if (cash == null) return;
        ui.draggedCashAmount = cash.Balance;
        // As with a right click: the wheel works, and the icon follows the amount.
        ui.customDragAmount = true;
    }

    /// <summary>What stays in the slot, while the amount changes.</summary>
    public static void ShowLeft(ItemUIManager ui)
    {
        if (!VaultMenu.IsOpen || ui.draggedSlot == null) return;
        var cash = CashOf(ui.draggedSlot.assignedSlot);
        var shown = ui.draggedSlot.ItemUI?.TryCast<ItemUI_Cash>();
        if (cash != null && shown != null) shown.SetDisplayedBalance(Math.Max(0f, cash.Balance - ui.draggedCashAmount));
    }

    /// <summary>Shift and click. True when it was done here.</summary>
    public static bool QuickMove(ItemUIManager ui)
    {
        if (!VaultMenu.IsOpen || !ui.QuickMoveEnabled || ui.draggedSlot == null) return false;
        if (!Input.GetKey(KeyCode.LeftShift) && !ui.canControllerQuickMove) return false;
        var from = ui.draggedSlot.assignedSlot;
        var cash = CashOf(from);
        if (cash == null) return false;
        bool some = GameInput.GetButtonDown(GameInput.ButtonCode.SecondaryClick) || ui.controllerQuickMoveSingle;
        float amount = some ? Math.Min(RightClick, cash.Balance) : cash.Balance;
        var money = NetworkSingleton<MoneyManager>.Instance;
        if (amount > 0f)
        {
            if (VaultMenu.Holds(from))
            {
                Remove(from, cash, amount);
                money.ChangeCashBalance(amount, true, true);
            }
            else if (from.TryCast<CashSlot>() == null) return false;
            else if (VaultMenu.Add(amount)) money.ChangeCashBalance(-amount, true, true);
        }
        ui.draggedSlot = null;
        ui.onItemMoved?.Invoke();
        return true;
    }

    /// <summary>
    /// Dropped on a stack of the vault. What is moved here is taken off the drag, and the game only
    /// puts the icon away. Every other drop has no limit, and stays the game's.
    /// </summary>
    public static void Dropped(ItemUIManager ui)
    {
        if (!VaultMenu.IsOpen || ui.draggedSlot == null || ui.HoveredSlot == null) return;
        var from = ui.draggedSlot.assignedSlot;
        var to = ui.HoveredSlot.assignedSlot;
        var cash = CashOf(from);
        if (cash == null || to == null || !VaultMenu.Holds(to)) return;
        float amount = Math.Min(ui.draggedCashAmount, cash.Balance);
        if (to.ItemInstance == null)
        {
            ui.draggedCashAmount = Math.Min(amount, Rules.MaxStack);
            return;
        }
        var there = CashOf(to);
        if (there == null) return;
        ui.draggedCashAmount = 0f;
        if (to.Pointer == from.Pointer || to.IsLocked || to.IsAddLocked || !ui.CanDragFromSlot(ui.draggedSlot)) return;
        amount = Math.Min(amount, Rules.MaxStack - there.Balance);
        if (amount <= 0f) return;
        there.ChangeBalance(amount);
        to.ReplicateStoredInstance();
        Remove(from, cash, amount);
    }

    private static void Remove(ItemSlot slot, CashInstance cash, float amount)
    {
        if (amount >= cash.Balance) { slot.ClearStoredInstance(); return; }
        cash.ChangeBalance(-amount);
        slot.ReplicateStoredInstance();
    }

    /// <summary>The wheel, past the game's own steps. True when it was done here.</summary>
    public static bool Scrolled(ItemUIManager ui, CashInstance cash, bool up)
    {
        float now = ui.draggedCashAmount;
        if (!VaultMenu.IsOpen || cash == null || (up ? now < GameLimit : now <= GameLimit)) return false;
        ui.draggedCashAmount = Rules.NextCash(now, cash.Balance, up);
        return true;
    }
}

[HarmonyPatch(typeof(ItemUIManager), nameof(ItemUIManager.StartDragCash))]
internal static class CashGrab
{
    private static bool Prefix(ItemUIManager __instance)
    {
        bool done = false;
        Mod.Guard("vault click", () => done = VaultDrag.QuickMove(__instance));
        return !done;
    }

    private static void Postfix(ItemUIManager __instance) => Mod.Guard("vault grab", () => VaultDrag.Grabbed(__instance));
}

[HarmonyPatch(typeof(ItemUIManager), nameof(ItemUIManager.UpdateCashDragSelectorUI))]
internal static class CashShown
{
    private static void Postfix(ItemUIManager __instance) => Mod.Guard("vault label", () => VaultDrag.ShowLeft(__instance));
}

[HarmonyPatch(typeof(ItemUIManager), nameof(ItemUIManager.EndCashDrag))]
internal static class CashDrop
{
    private static void Prefix(ItemUIManager __instance) => Mod.Guard("vault drop", () => VaultDrag.Dropped(__instance));
}

[HarmonyPatch(typeof(ItemUIManager), nameof(ItemUIManager.AddCashAmount))]
internal static class CashMore
{
    private static bool Prefix(ItemUIManager __instance, CashInstance instance)
    {
        bool done = false;
        Mod.Guard("vault wheel", () => done = VaultDrag.Scrolled(__instance, instance, true));
        return !done;
    }
}

[HarmonyPatch(typeof(ItemUIManager), nameof(ItemUIManager.SubtractCashAmount))]
internal static class CashLess
{
    private static bool Prefix(ItemUIManager __instance, CashInstance instance)
    {
        bool done = false;
        Mod.Guard("vault wheel", () => done = VaultDrag.Scrolled(__instance, instance, false));
        return !done;
    }
}
