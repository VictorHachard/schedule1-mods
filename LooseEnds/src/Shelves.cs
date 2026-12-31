using Il2CppScheduleOne.Employees;
using Il2CppScheduleOne.ItemFramework;
using Il2CppScheduleOne.Management;
using Il2CppScheduleOne.ObjectScripts;
using Il2CppScheduleOne.Product;
using Il2CppScheduleOne.Product.Packaging;
using UnityEngine;
using Prop = Il2CppScheduleOne.Property.Property;

namespace LooseEnds;

/// <summary>What the shelves of a property hold for a station. Read when a decision is due, never kept.</summary>
internal sealed class Shelves
{
    private readonly PackagingStation _station;
    private readonly List<PlaceableStorageEntity> _all = new();
    private readonly Prop _property;

    public Shelves(Prop property, PackagingStation station)
    {
        _property = property;
        _station = station;
        foreach (var b in property.BuildableItems)
        {
            var shelf = b == null ? null : b.TryCast<PlaceableStorageEntity>();
            // The safe is for cash, lockers and beds for the wages.
            if (shelf != null && !shelf.IsDestroyed && shelf.StorageEntity != null && shelf.ItemInstance?.ID is not (null or "safe" or "locker" or "bed")) _all.Add(shelf);
        }
        _all = _all.OrderBy(s => (s.transform.position - station.transform.position).sqrMagnitude).ToList();
    }

    public static PackagingDefinition? PackagingOf(ItemSlot slot) =>
        slot.ItemInstance == null ? null : slot.ItemInstance.Definition.TryCast<PackagingDefinition>();

    public static ProductItemInstance? Unpacked(ItemSlot slot)
    {
        var product = slot.ItemInstance?.TryCast<ProductItemInstance>();
        return product != null && product.AppliedPackaging == null ? product : null;
    }

    private static bool CanTake(ItemSlot s) => s.ItemInstance != null && s.Quantity > 0 && !s.IsLocked && !s.IsRemovalLocked;

    /// <summary>The containers this station accepts, by the units they hold.</summary>
    /// <param name="ours">The mod's own filter on the slot, which must not weigh on the choice.</param>
    public Dictionary<int, int> Packaging(ItemFilter? ours)
    {
        var count = new Dictionary<int, int>();
        foreach (var shelf in _all)
            foreach (var s in shelf.OutputSlots)
                if (CanTake(s) && PackagingOf(s) is { } p && Accepts(_station.PackagingSlot, s.ItemInstance, ours))
                    count[p.Quantity] = count.GetValueOrDefault(p.Quantity) + s.Quantity;
        return count;
    }

    private static bool Accepts(ItemSlot slot, ItemInstance item, ItemFilter? ours)
    {
        foreach (var f in slot.HardFilters)
            if (f.Pointer != ours?.Pointer && !f.DoesItemMatchFilter(item)) return false;
        // The player can keep this slot for one kind of packaging.
        return slot.DoesItemMatchPlayerFilters(item);
    }

    /// <summary>The same product and quality, on a shelf or in the hands of somebody working here.</summary>
    public int Elsewhere(ItemInstance product)
    {
        int n = 0;
        foreach (var shelf in _all) foreach (var s in shelf.OutputSlots) if (CanTake(s) && Same(s, product)) n += s.Quantity;
        return n;
    }

    /// <summary>Somebody is carrying this product: it may be on its way here.</summary>
    public bool Carried(ItemInstance product)
    {
        foreach (var e in _property.Employees)
            if (e != null && e.Inventory != null)
                foreach (var s in e.Inventory.ItemSlots) if (Same(s, product)) return true;
        return false;
    }

    private static bool Same(ItemSlot s, ItemInstance product) => Unpacked(s) != null && s.ItemInstance.CanStackWith(product, false);

    // ---- the ends of a trip, nearest to the station first: some can't be walked to ----

    public List<(ITransitEntity From, ItemInstance Item)> ProductSources(ItemInstance product) => Sources(s => Same(s, product));

    public List<(ITransitEntity From, ItemInstance Item)> PackagingSources(int size, ItemFilter? ours) =>
        Sources(s => PackagingOf(s)?.Quantity == size && Accepts(_station.PackagingSlot, s.ItemInstance, ours));

    private List<(ITransitEntity, ItemInstance)> Sources(Func<ItemSlot, bool> wanted)
    {
        var found = new List<(ITransitEntity, ItemInstance)>();
        foreach (var shelf in _all)
            foreach (var s in shelf.OutputSlots)
            {
                if (!CanTake(s) || !wanted(s)) continue;
                found.Add((shelf.Cast<ITransitEntity>(), s.ItemInstance));
                break;
            }
        return found;
    }

    /// <summary>Where the containers can go: first with others of their kind.</summary>
    public List<ITransitEntity> RoomsFor(ItemInstance item, int amount, Packager handler)
    {
        var alike = new List<ITransitEntity>();
        var others = new List<ITransitEntity>();
        foreach (var shelf in _all)
        {
            var entity = shelf.Cast<ITransitEntity>();
            if (entity.GetInputCapacityForItem(item, handler, true) < amount) continue;
            bool same = false;
            foreach (var s in shelf.OutputSlots) same |= s.ItemInstance?.ID == item.ID;
            (same ? alike : others).Add(entity);
        }
        alike.AddRange(others);
        return alike;
    }
}
