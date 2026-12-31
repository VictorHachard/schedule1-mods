using Il2CppScheduleOne;
using Il2CppScheduleOne.Delivery;
using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.Employees;
using Il2CppScheduleOne.ItemFramework;
using Il2CppScheduleOne.Management;
using Il2CppScheduleOne.ObjectScripts;
using Il2CppScheduleOne.Property;

namespace AutoDeliveries;

/// <summary>A property as it stands now: what it holds, what is on its way, and what its handlers can put away.</summary>
internal sealed class Site
{
    private static readonly Dictionary<string, ItemInstance> Samples = new();

    private readonly Property _property;
    private readonly Dictionary<string, int> _count = new(), _coming = new();
    private readonly Dictionary<string, List<Slot>> _slots = new();

    /// <summary>A handler has a route from a dock, paid or not.</summary>
    public bool HasRoute { get; private set; }
    /// <summary>A handler with such a route works today.</summary>
    public bool HasWorker { get; private set; }

    public Site(Property property)
    {
        _property = property;
        foreach (var b in property.BuildableItems)
        {
            var store = b.TryCast<PlaceableStorageEntity>();
            if (store != null) Add(store.StorageEntity.ItemSlots);
        }
        foreach (var e in property.Employees)
            if (e.Inventory != null) Add(e.Inventory.ItemSlots);
        foreach (var d in Incoming())
            foreach (var (item, n) in Cargo(d)) _coming[item] = (_coming.TryGetValue(item, out int c) ? c : 0) + n;
    }

    public static Property? Find(string code)
    {
        foreach (var p in Property.OwnedProperties) if (p.PropertyCode == code) return p;
        return null;
    }

    public static ItemInstance Sample(string id)
    {
        // Kept by the game's own registry; a sample is only used to ask slots and filters about it.
        if (!Samples.TryGetValue(id, out var item)) Samples[id] = item = Registry.GetItem(id).GetDefaultInstance(1);
        return item;
    }

    public static void Reset() => Samples.Clear();

    /// <summary>On the shelves and in the hands of the employees.</summary>
    public int Here(string item) => _count.TryGetValue(item, out int n) ? n : 0;

    /// <summary>In a van that is on its way or still being unloaded.</summary>
    public int Coming(string item) => _coming.TryGetValue(item, out int n) ? n : 0;

    public int HereOrComing(string item) => Here(item) + Coming(item);

    /// <summary>The free docks, each with the routes that empty it, once room is set aside for what is on its way.</summary>
    public List<(int Index, List<Route> Routes)> FreeDocks()
    {
        var docks = new List<(int, List<Route>)>();
        var routes = new List<List<Route>>();
        for (int i = 0; i < _property.LoadingDocks.Length; i++) routes.Add(RoutesFrom(_property.LoadingDocks[i]));

        var taken = new HashSet<int>();
        foreach (var d in Incoming())
        {
            taken.Add(d.LoadingDockIndex);
            if (d.LoadingDockIndex < 0 || d.LoadingDockIndex >= routes.Count) continue;
            foreach (var (item, n) in Cargo(d)) Planner.Book(routes[d.LoadingDockIndex], item, n);
        }
        for (int i = 0; i < routes.Count; i++)
            if (routes[i].Count > 0 && !taken.Contains(i) && !_property.LoadingDocks[i].IsInUse) docks.Add((i, routes[i]));
        return docks;
    }

    private List<Route> RoutesFrom(LoadingDock dock)
    {
        var found = new List<Route>();
        string source = dock.GUID.ToString();
        // Routes given to the property replace those of its handlers.
        var shared = SharedRoutes.Of(_property);
        foreach (var e in _property.Employees)
        {
            var handler = e.TryCast<Packager>();
            if (handler == null || handler.Fired) continue;
            // Without a bed they stay idle even when paid, and the van would never leave.
            bool works = handler.PaidForToday && handler.GetHome() != null;
            if (shared.Length > 0)
            {
                foreach (var r in shared) Add(r, works);
                if (works) break;
            }
            else foreach (var r in handler.configuration.Routes.Routes) Add(r, works);
        }

        void Add(AdvancedTransitRoute r, bool works)
        {
            if (r.Source == null || r.Destination == null || r.Source.GUID.ToString() != source) return;
            HasRoute = true;
            if (!works) return;
            HasWorker = true;
            var filter = r.Filter;
            found.Add(new Route(SlotsOf(r.Destination), id => filter.DoesItemMeetFilter(Sample(id))));
        }
        return found;
    }

    // Shared between routes: two docks may fill the same shelf.
    private List<Slot> SlotsOf(ITransitEntity destination)
    {
        string guid = destination.GUID.ToString();
        if (_slots.TryGetValue(guid, out var slots)) return slots;
        _slots[guid] = slots = new List<Slot>();
        foreach (var s in destination.InputSlots)
        {
            var slot = s;
            slots.Add(new Slot(slot.ItemInstance?.ID, id => slot.GetCapacityForItem(Sample(id), true)));
        }
        return slots;
    }

    private IEnumerable<DeliveryInstance> Incoming()
    {
        foreach (var d in NetworkSingleton<DeliveryManager>.Instance.Deliveries)
            if (d.DestinationCode == _property.PropertyCode && d.Status != EDeliveryStatus.Completed) yield return d;
    }

    // Once parked, a van holds only what is left to unload.
    private static IEnumerable<(string, int)> Cargo(DeliveryInstance d)
    {
        if (d.ActiveVehicle != null)
        {
            foreach (var s in d.ActiveVehicle.Vehicle.Storage.ItemSlots)
                if (s.ItemInstance != null) yield return (s.ItemInstance.ID, s.Quantity);
        }
        else foreach (var i in d.Items) yield return (i.String, i.Int);
    }

    private void Add(Il2CppSystem.Collections.Generic.List<ItemSlot> slots)
    {
        foreach (var s in slots) if (s.ItemInstance != null) Add(s.ItemInstance.ID, s.Quantity);
    }

    private void Add(string item, int n) => _count[item] = Here(item) + n;
}
