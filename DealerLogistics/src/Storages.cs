using Il2CppScheduleOne.ItemFramework;
using Il2CppScheduleOne.Money;
using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.ObjectScripts;
using Il2CppScheduleOne.Product;
using Il2CppScheduleOne.Storage;
using UnityEngine;
using GameProperty = Il2CppScheduleOne.Property.Property;

namespace DealerLogistics;

internal sealed class Store
{
    public PlaceableStorageEntity Entity = null!;
    public GameProperty Property = null!;
    public bool IsVault, IsStock;
    public Access Access = null!;

    public bool Alive => Entity != null && Entity.StorageEntity != null && !Entity.IsDestroyed;
    public Il2CppSystem.Collections.Generic.List<ItemSlot> Slots => Entity.StorageEntity.ItemSlots;
    public string Place => Property.PropertyName;

    /// <summary>Where employees arrive: the spot outside the property that NPCs can walk to.</summary>
    public Vector3 Entrance => Property.NPCSpawnPoint != null ? Property.NPCSpawnPoint.position : Entity.transform.position;

    public Vector3 AccessPoint
    {
        get
        {
            var points = Entity.AccessPoints;
            return points != null && points.Length > 0 && points[0] != null ? points[0].position : Entity.transform.position;
        }
    }
}

/// <summary>The safes and shelves dealers may use, refreshed one property per tick.</summary>
internal static class Storages
{
    public const string SafeId = "safe";
    private static readonly Dictionary<string, List<Store>> ByProperty = new();
    private static int _cursor;

    /// <summary>True once every owned property has been looked at.</summary>
    public static bool Ready { get; private set; }

    public static void Reset()
    {
        ByProperty.Clear();
        _cursor = 0;
        Ready = false;
    }

    public static void ScanNextProperty()
    {
        var owned = GameProperty.OwnedProperties;
        if (owned == null || owned.Count == 0) return;
        if (_cursor >= owned.Count) { _cursor = 0; Ready = true; }
        Scan(owned[_cursor++]);
    }

    public static void ScanAll()
    {
        foreach (var p in GameProperty.OwnedProperties) Scan(p);
    }

    private static void Scan(GameProperty property)
    {
        if (property == null) return;
        var found = new List<Store>();
        var items = property.BuildableItems;
        for (int i = 0; i < items.Count; i++)
        {
            var entity = items[i]?.TryCast<PlaceableStorageEntity>();
            if (entity == null || entity.StorageEntity == null) continue;
            if (!CanBeUsed(entity)) continue;
            var access = Assignments.For(entity);
            if (access.Nobody) continue;
            bool vault = IsVault(entity);
            found.Add(new Store { Entity = entity, Property = property, IsVault = vault, IsStock = !vault, Access = access });
        }
        ByProperty[property.PropertyCode] = found;
    }

    /// <summary>Lockers and beds hold the employees' wages: not for dealers.</summary>
    public static bool CanBeUsed(PlaceableStorageEntity entity) => entity.ItemInstance?.ID is not (null or "locker" or "bed");

    public static bool IsVault(PlaceableStorageEntity? entity) => entity?.ItemInstance?.ID == SafeId;

    public static Store? NearestVault(Vector3 from, string dealer) =>
        Nearest(from, dealer, s => s.IsVault && HasCashRoom(s.Slots));

    public static Store? NearestStock(Vector3 from, string dealer, Func<ItemInstance, bool> wanted) =>
        Nearest(from, dealer, s => s.IsStock && HasAny(s, wanted));

    public static bool AnyFor(string dealer) => Nearest(Vector3.zero, dealer, _ => true) != null;

    private static Store? Nearest(Vector3 from, string dealer, Func<Store, bool> usable)
    {
        Store? best = null;
        float bestScore = float.MaxValue;
        foreach (var list in ByProperty.Values)
            foreach (var s in list)
            {
                if (!s.Alive || !s.Access.Allows(dealer) || !usable(s)) continue;
                float score = (s.Entrance - from).magnitude;
                if (score < bestScore) { best = s; bestScore = score; }
            }
        return best;
    }

    private static bool HasAny(Store s, Func<ItemInstance, bool> wanted)
    {
        var slots = s.Slots;
        for (int i = 0; i < slots.Count; i++)
            if (IsSellable(slots[i]) && wanted(slots[i].ItemInstance)) return true;
        return false;
    }

    /// <summary>Dealers only sell packaged product.</summary>
    public static bool IsSellable(ItemSlot? slot)
    {
        if (slot?.ItemInstance == null || slot.IsLocked || slot.IsRemovalLocked) return false;
        return slot.ItemInstance.TryCast<ProductItemInstance>()?.AppliedPackaging != null;
    }

    // ---- cash ----

    // The stacks that can take more cash, the ones already started first. Empty slots count as $0.
    private static List<(ItemSlot Slot, float Held)> CashStacks(Il2CppSystem.Collections.Generic.List<ItemSlot> slots)
    {
        var started = new List<(ItemSlot, float)>();
        var empty = new List<(ItemSlot, float)>();
        for (int i = 0; i < slots.Count; i++)
        {
            var s = slots[i];
            if (s == null || s.IsLocked || s.IsAddLocked) continue;
            if (s.ItemInstance == null) empty.Add((s, 0f));
            else if (s.ItemInstance.TryCast<CashInstance>() is { } cash) started.Add((s, cash.Balance));
        }
        started.AddRange(empty);
        return started;
    }

    private static bool HasCashRoom(Il2CppSystem.Collections.Generic.List<ItemSlot> slots) =>
        CashStacks(slots).Any(s => s.Held < Rules.MaxStack);

    public static float CashIn(Il2CppSystem.Collections.Generic.List<ItemSlot> slots)
    {
        float total = 0f;
        for (int i = 0; i < slots.Count; i++) total += slots[i]?.ItemInstance?.TryCast<CashInstance>()?.Balance ?? 0f;
        return total;
    }

    /// <summary>
    /// Adds cash whatever the amount: the $1,000 limit only exists in the drag and drop menu.
    /// All or nothing: false when it doesn't fit, with the slots left as they were.
    /// </summary>
    public static bool AddCash(Il2CppSystem.Collections.Generic.List<ItemSlot> slots, float amount)
    {
        var stacks = CashStacks(slots);
        var after = Rules.Spread(stacks.Select(s => s.Held).ToList(), amount);
        if (after == null) return false;
        for (int i = 0; i < stacks.Count; i++)
            if (after[i] != stacks[i].Held) stacks[i].Slot.SetStoredItem(NetworkSingleton<MoneyManager>.Instance.GetCashInstance(after[i]));
        return true;
    }
}
