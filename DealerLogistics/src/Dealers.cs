using HarmonyLib;
using Il2CppFishNet;
using Il2CppScheduleOne.Economy;
using Il2CppScheduleOne.ItemFramework;
using Il2CppScheduleOne.Map;
using Il2CppScheduleOne.NPCs;
using Il2CppScheduleOne.Persistence.Datas;
using Il2CppScheduleOne.UI.Phone.Messages;
using UnityEngine;

namespace DealerLogistics;

/// <summary>More pockets. The extra slots come right after the game's own, before a save is read into them.</summary>
[HarmonyPatch(typeof(NPC), nameof(NPC.ApplyNPCData))]
internal static class Pockets
{
    private static void Postfix(NPC __instance) => Mod.Guard("pockets", () =>
    {
        var inventory = __instance.TryCast<Dealer>() == null ? null : __instance.Inventory;
        if (inventory == null) return;
        // As many as a save made with the mod can carry without it.
        int wanted = Math.Min(Mod.InventorySlots.Value, Reserve.GamePockets + Dealer.OVERFLOW_SLOT_COUNT);
        while (inventory.ItemSlots.Count < wanted)
        {
            int before = inventory.ItemSlots.Count;
            new ItemSlot().SetSlotOwner(inventory.Cast<IItemSlotOwner>());
            if (inventory.ItemSlots.Count == before) throw new InvalidOperationException("slot not added");
        }
    });
}

/// <summary>Saved so that nothing is lost if the mod is taken out. The save is only changed when both texts are ready.</summary>
[HarmonyPatch(typeof(NPC), nameof(NPC.GetSaveData))]
internal static class PocketsSaved
{
    private const string Pockets = "Inventory";

    private static void Postfix(NPC __instance, DynamicSaveData __result) => Mod.Guard("pockets saved", () =>
    {
        if (__result == null || __instance.TryCast<Dealer>() == null || !__result.TryGetData(Pockets, out string pockets)) return;
        if (Reserve.Fill(__result.BaseData, pockets) is not { } texts) return;
        foreach (var data in __result.AdditionalDatas)
        {
            if (data.Name != Pockets) continue;
            data.Contents = texts.Pockets;
            __result.BaseData = texts.Dealer;
            if (texts.Left > 0) Mod.Log.Warning($"{__instance.FirstName} carries {texts.Left} items that only this mod can load.");
            return;
        }
    });
}

/// <summary>Dealers in charge of their whole district: every customer unlocked there goes to them.</summary>
internal static class Districts
{
    private const float Every = 0.25f, AnswerSeconds = 5f;
    private const int GameLimit = 10;
    private static readonly Dictionary<EMapRegion, int> People = new();
    // Asked for, and not yet seen on the dealer: the answer takes a few frames.
    private static readonly Dictionary<string, float> Asked = new();
    private static float _next;

    public static void Reset()
    {
        People.Clear();
        Asked.Clear();
        _next = 0f;
    }

    /// <summary>A dealer can serve as many customers as live in their district, and never fewer than in the game.</summary>
    public static int Limit(Dealer d)
    {
        if (Mod.MaxCustomers.Value > 0) return Math.Max(Mod.MaxCustomers.Value, GameLimit);
        if (People.Count == 0)
        {
            foreach (var list in new[] { Customer.UnlockedCustomers, Customer.LockedCustomers })
                foreach (var c in list)
                    if (c != null && c.NPC != null) People[c.NPC.Region] = People.GetValueOrDefault(c.NPC.Region) + 1;
        }
        return Math.Max(People.GetValueOrDefault(d.Region), GameLimit);
    }

    /// <summary>One customer at a time. Those the player gave to somebody else stay there.</summary>
    public static void Tick()
    {
        if (Time.time < _next || Assignments.Districts.Count == 0) return;
        _next = Time.time + Every;
        foreach (var d in Dealer.AllPlayerDealers)
        {
            if (d == null || !d.IsRecruited || !Assignments.Districts.Contains(d.ID)) continue;
            if (d.AssignedCustomers.Count >= Limit(d)) continue;
            foreach (var c in Customer.UnlockedCustomers)
            {
                if (c == null || c.NPC == null || c.AssignedDealer != null || c.NPC.Region != d.Region) continue;
                if (Asked.TryGetValue(c.NPC.ID, out float until) && Time.time < until) return;
                Asked[c.NPC.ID] = Time.time + AnswerSeconds;
                d.AddCustomer_Server(c.NPC.ID);
                Mod.Log.Msg($"{d.FirstName}: now serves {c.NPC.FirstName}.");
                return;
            }
        }
    }

    public static void Set(Dealer d, bool on)
    {
        if (on) Assignments.Districts.Add(d.ID); else Assignments.Districts.Remove(d.ID);
        _next = 0f;
    }
}

/// <summary>Taking a customer of the district away by hand means the dealer no longer runs all of it.</summary>
[HarmonyPatch(typeof(DealerManagementApp), nameof(DealerManagementApp.RemoveCustomer))]
internal static class CustomerRemoved
{
    private static void Prefix(DealerManagementApp __instance, Customer customer) => Mod.Guard("remove customer", () =>
    {
        var d = __instance.SelectedDealer;
        if (InstanceFinder.IsServer && d != null && customer?.NPC != null && customer.NPC.Region == d.Region) Districts.Set(d, false);
    });
}
