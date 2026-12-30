using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.Employees;
using Il2CppScheduleOne.ItemFramework;
using Il2CppScheduleOne.Management;
using Il2CppScheduleOne.Persistence;
using Il2CppScheduleOne.Persistence.Datas;
using UnityEngine;
using UnityEngine.Events;
using Prop = Il2CppScheduleOne.Property.Property;

namespace SupplyLines;

/// <summary>A route of a place: the game's own route object, plus what we know of it.</summary>
internal sealed class PlaceRoute
{
    public readonly AdvancedTransitRoute Game;
    public State State;
    /// <summary>Since when something could have been moved.</summary>
    public float WaitingSince = -1f;
    /// <summary>Nobody could walk there: tried again after this time.</summary>
    public float BlockedUntil;
    public Packager? Mover;

    public PlaceRoute(AdvancedTransitRoute game) => Game = game;

    public bool Complete => Game.Source != null && Game.Destination != null && !Game.Source.IsDestroyed && !Game.Destination.IsDestroyed;
}

/// <summary>One property and its routes.</summary>
internal sealed class Place
{
    public readonly Prop Property;
    public readonly List<PlaceRoute> Routes = new();
    public Place(Prop property) => Property = property;

    public int Limit => Rules.Limit(Property.EmployeeCapacity, Mod.Small.Value, Mod.Medium.Value, Mod.Large.Value);

    public IEnumerable<Packager> Handlers()
    {
        foreach (var e in Property.Employees)
        {
            var h = e == null ? null : e.TryCast<Packager>();
            if (h != null && !h.Fired) yield return h;
        }
    }
}

/// <summary>The routes of every property. Saved next to the game's files, so they follow the save.</summary>
internal static class Places
{
    private const string FileName = "SupplyLines.json";
    // A few routes per frame: fifty of them are looked at within a fifth of a second, and never all at once.
    private const int PerFrame = 5;

    private static Dictionary<string, Place> _all = new();
    // Properties not owned any more, or unknown: kept as they were.
    private static Dictionary<string, List<SavedRoute>> _others = new();
    private static readonly List<PlaceRoute> _queue = new();
    private static UnityAction? _onSaved;
    private static bool _loaded;
    private static int _next;

    public static Place For(Prop property)
    {
        // Another mod or a handler can ask before our first update. Answering before the file is read
        // would leave the place empty, and the next save would erase its routes.
        EnsureLoaded();
        if (!_all.TryGetValue(property.PropertyCode, out var place))
        {
            _all[property.PropertyCode] = place = new Place(property);
            if (_others.Remove(property.PropertyCode, out var saved))
                foreach (var r in saved) place.Routes.Add(new PlaceRoute(ToGame(r)));
        }
        return place;
    }

    public static void Reset()
    {
        _all = new();
        _others = new();
        _queue.Clear();
        _next = 0;
        _loaded = false;
    }

    // ---- state ----

    public static void Tick()
    {
        if (_next >= _queue.Count)
        {
            _next = 0;
            _queue.Clear();
            foreach (var p in _all.Values) _queue.AddRange(p.Routes);
        }
        for (int i = 0; i < PerFrame && _next < _queue.Count; i++) Look(_queue[_next++]);
    }

    public static void Look(PlaceRoute r)
    {
        bool complete = r.Complete;
        if (r.Mover != null && !Workers.IsMoving(r.Mover, r)) r.Mover = null;
        bool ready = complete && r.Game.GetItemReadyToMove() != null;
        bool hasItem = ready || (complete && HasItem(r.Game));
        r.State = Rules.StateOf(complete, r.Mover != null, Time.time >= r.BlockedUntil, hasItem, ready);
        if (r.State != State.Ready) r.WaitingSince = -1f;
        else if (r.WaitingSince < 0f) r.WaitingSince = Time.time;
    }

    private static bool HasItem(AdvancedTransitRoute route)
    {
        foreach (var s in route.Source.OutputSlots)
            if (s.ItemInstance != null && s.Quantity > 0 && route.Filter.DoesItemMeetFilter(s.ItemInstance)) return true;
        return false;
    }

    // ---- file ----

    public static void EnsureLoaded()
    {
        if (_loaded) return;
        _loaded = true;
        // The game deletes files it doesn't know from the save folder each time it saves,
        // so ours is written again right after.
        _onSaved ??= (UnityAction)(() => Mod.Guard("save", Save));
        var saves = Singleton<SaveManager>.Instance;
        saves.onSaveComplete.RemoveListener(_onSaved);
        saves.onSaveComplete.AddListener(_onSaved);
        string path = FilePath;
        if (File.Exists(path)) _others = RouteFile.Read(File.ReadAllText(path));
        int count = _others.Values.Sum(r => r.Count);
        foreach (var p in Prop.OwnedProperties) if (p != null) For(p);
        if (count > 0) Mod.Log.Msg($"{count} routes loaded.");
    }

    private static string FilePath => Path.Combine(Singleton<LoadManager>.Instance.LoadedGameFolderPath, FileName);

    private static void Save()
    {
        if (!_loaded || !Mod.IsHostInGame) return;
        var doc = new Dictionary<string, List<SavedRoute>>(_others);
        foreach (var (code, place) in _all) doc[code] = place.Routes.Select(r => ToSaved(r.Game)).ToList();
        string path = FilePath;
        File.WriteAllText(path + ".tmp", RouteFile.Write(doc));
        File.Move(path + ".tmp", path, true);
    }

    public static SavedRoute ToSaved(AdvancedTransitRoute route)
    {
        var data = route.GetData();
        var items = new List<string>();
        if (data.FilterItemIDs != null) foreach (var id in data.FilterItemIDs) items.Add(id);
        return new SavedRoute(route.Source == null ? "" : data.SourceGUID ?? "", route.Destination == null ? "" : data.DestinationGUID ?? "", (int)data.FilterMode, items);
    }

    public static AdvancedTransitRoute ToGame(SavedRoute r)
    {
        var items = new Il2CppSystem.Collections.Generic.List<string>();
        foreach (var id in r.Items) items.Add(id);
        return new AdvancedTransitRoute(new AdvancedTransitRouteData(r.From, r.To, (ManagementItemFilter.EMode)r.Mode, items));
    }

    /// <summary>Copies the handlers' own routes. Theirs stay: without the mod, the game goes on as before.</summary>
    public static int CopyFromHandlers(Place place)
    {
        var theirs = new List<SavedRoute>();
        foreach (var h in place.Handlers())
            foreach (var r in h.configuration.Routes.Routes) theirs.Add(ToSaved(r));
        var add = RouteFile.Missing(place.Routes.Select(r => ToSaved(r.Game)).ToList(), theirs, place.Limit);
        foreach (var r in add) place.Routes.Add(new PlaceRoute(ToGame(r)));
        return add.Count;
    }
}
