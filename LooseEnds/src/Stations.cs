using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.Employees;
using Il2CppScheduleOne.GameTime;
using Il2CppScheduleOne.ItemFramework;
using Il2CppScheduleOne.Management;
using Il2CppScheduleOne.ObjectScripts;
using Il2CppScheduleOne.UI;
using UnityEngine;

namespace LooseEnds;

/// <summary>
/// Watches the packing stations given to handlers, and hands out one trip at a time when one of them is
/// stuck. The walk, the hands and the slots are the game's own.
/// </summary>
internal static class Stations
{
    private const float RetrySeconds = 15f;

    private sealed class Watch
    {
        public PackagingStation Station = null!;
        /// <summary>What the station looked like, and since when.</summary>
        public string Look = "";
        public float Since, NotBefore;
        public Packager? Mover;
        public TransitRoute? Route;
        /// <summary>The jars are leaving for baggies: what may come into the slot meanwhile.</summary>
        public ItemFilter_ID? Only;
        public float OnlyUntil;
        public bool Lent;
        public int WarnedDay = -1;
    }

    private static readonly Dictionary<IntPtr, Watch> Watches = new();
    /// <summary>The stations whose containers are lent to a handler, by the station.</summary>
    private static readonly Dictionary<IntPtr, Watch> LentOnes = new();
    private static readonly Dictionary<IntPtr, (Watch Watch, TransitRoute Route, ItemInstance Item, int Amount)> Orders = new();

    public static void Reset()
    {
        Watches.Clear();
        LentOnes.Clear();
        Orders.Clear();
    }

    // ---- several times a second: only the stations with something going on ----

    public static void Tick()
    {
        foreach (var key in Watches.Keys.ToList())
        {
            var w = Watches[key];
            if (w.Station == null || w.Station.IsDestroyed)
            {
                w.Route?.Destroy();
                LentOnes.Remove(key);
                Watches.Remove(key);
                continue;
            }
            if (w.Mover != null && !IsMoving(w)) Finish(w);
            if (w.Lent && w.Station.PackagingSlot.ItemInstance == null) TakeBack(w);
            if (w.Only != null && (Time.time > w.OnlyUntil || w.Station.PackagingSlot.ItemInstance != null && !w.Lent || w.Station.PlayerUserObject != null)) Reopen(w);
        }
    }

    private static bool IsMoving(Watch w)
    {
        var move = w.Mover!.MoveItemBehaviour;
        return !w.Mover.Fired && move.Enabled && move.assignedRoute != null && move.assignedRoute.Pointer == w.Route!.Pointer;
    }

    private static void Finish(Watch w)
    {
        TakeBack(w);
        w.Mover = null;
        // A route stays subscribed to the game's clock until it is destroyed.
        w.Route?.Destroy();
        w.Route = null;
        w.NotBefore = Time.time + 1f;
    }

    // The game only lets a handler take from the output of a station. The slot of the containers is lent
    // to it for the time of one pick up.
    private static void Lend(Watch w)
    {
        if (w.Lent) return;
        w.Station.OutputSlots.Add(w.Station.PackagingSlot);
        w.Lent = true;
        LentOnes[w.Station.Pointer] = w;
    }

    /// <summary>
    /// The other routes that start at this station must not see the containers as goods to carry: they are
    /// out of sight while the game looks for something to move.
    /// </summary>
    public static bool Hide(ITransitEntity? source)
    {
        if (LentOnes.Count == 0 || source == null || !LentOnes.TryGetValue(source.Pointer, out var w)) return false;
        Remove(w);
        return true;
    }

    public static void ShowAgain(ITransitEntity source)
    {
        if (LentOnes.TryGetValue(source.Pointer, out var w)) w.Station.OutputSlots.Add(w.Station.PackagingSlot);
    }

    private static void TakeBack(Watch w)
    {
        if (!w.Lent) return;
        w.Lent = false;
        LentOnes.Remove(w.Station.Pointer);
        Remove(w);
    }

    private static void Remove(Watch w)
    {
        var slots = w.Station.OutputSlots;
        for (int i = slots.Count - 1; i >= 0; i--) if (slots[i].Pointer == w.Station.PackagingSlot.Pointer) slots.RemoveAt(i);
    }

    // Without this, a route that supplies the station would bring the jars straight back.
    private static void Only(Watch w, string id)
    {
        Reopen(w);
        var ids = new Il2CppSystem.Collections.Generic.List<string>();
        ids.Add(id);
        w.Only = new ItemFilter_ID(ids) { IsWhitelist = true };
        w.OnlyUntil = Time.time + 90f;
        w.Station.PackagingSlot.HardFilters.Add(w.Only);
    }

    private static void Reopen(Watch w)
    {
        if (w.Only == null) return;
        var filters = w.Station.PackagingSlot.HardFilters;
        for (int i = filters.Count - 1; i >= 0; i--) if (filters[i].Pointer == w.Only.Pointer) filters.RemoveAt(i);
        w.Only = null;
    }

    // ---- when a handler has nothing left to do at the stations ----

    /// <summary>True when one of this handler's stations needs a trip. It starts once the game is done with them.</summary>
    public static bool Prepare(Packager handler)
    {
        if (!Mod.IsHostInGame || handler.Fired || !handler.PaidForToday || handler.GetHome() == null || !handler.CanWork()) return false;
        if (handler.MoveItemBehaviour.Enabled || handler.IsAnyWorkInProgress()) return false;
        foreach (var station in handler.configuration.AssignedStations)
        {
            if (station == null || station.IsDestroyed || !station.IsAcceptingItems) continue;
            if (!Watches.TryGetValue(station.Pointer, out var w)) Watches[station.Pointer] = w = new Watch { Station = station };
            if (Consider(w, handler)) return true;
        }
        return false;
    }

    private static bool Consider(Watch w, Packager handler)
    {
        var station = w.Station;
        var product = station.ProductSlot.ItemInstance;
        var size = Shelves.PackagingOf(station.PackagingSlot)?.Quantity ?? 0;
        // By far the most common cases, and nothing is counted for them.
        if (product == null || Shelves.Unpacked(station.ProductSlot) == null || (size > 0 && station.ProductSlot.Quantity >= size))
        {
            w.Look = "";
            return false;
        }
        if (w.Mover != null || Time.time < w.NotBefore || station.PlayerUserObject != null || station.NPCUserObject != null) return false;

        string look = $"{product.ID} {station.ProductSlot.Quantity} {size}";
        if (look != w.Look)
        {
            w.Look = look;
            w.Since = Time.time;
        }
        if (w.Only == null && Time.time - w.Since < Mod.Patience.Value) return false;

        w.NotBefore = Time.time + RetrySeconds;
        var shelves = new Shelves(handler.AssignedProperty, station);
        if (shelves.Carried(product)) return false;
        var decision = Rules.Next(new Bench
        {
            Product = station.ProductSlot.Quantity,
            Size = size,
            Containers = station.PackagingSlot.Quantity,
            Elsewhere = shelves.Elsewhere(product),
            Output = OutputSize(station),
            Shelves = shelves.Packaging(w.Only),
        });
        return Plan(w, handler, shelves, product, decision);
    }

    private static int OutputSize(PackagingStation station)
    {
        var held = station.OutputSlot.ItemInstance;
        if (held == null) return 0;
        return held.TryCast<Il2CppScheduleOne.Product.ProductItemInstance>()?.AppliedPackaging?.Quantity ?? -1;
    }

    private static bool Plan(Watch w, Packager handler, Shelves shelves, ItemInstance product, Decision d)
    {
        var station = w.Station.Cast<ITransitEntity>();
        switch (d.Step)
        {
            case Step.FetchProduct:
                return shelves.ProductSources(product).Any(p => Order(w, handler, p.From, station, p.Item, d.Amount));

            case Step.BringPackaging:
                var packaging = shelves.PackagingSources(d.Size, w.Only);
                // A new batch came in while the jars were leaving: they are wanted again.
                if (w.Only != null && packaging.Count > 0 && !w.Only.IDs.Contains(packaging[0].Item.ID)) Reopen(w);
                return packaging.Any(c => Order(w, handler, c.From, station, c.Item, d.Amount));

            case Step.SetAside:
                var jars = w.Station.PackagingSlot.ItemInstance;
                var rooms = shelves.RoomsFor(jars, d.Amount, handler);
                if (rooms.Count == 0) { Warn(w, handler, Text.NoRoom); return false; }
                var small = shelves.PackagingSources(shelves.Packaging(w.Only).Keys.Where(k => k <= w.Station.ProductSlot.Quantity).Max(), w.Only);
                if (small.Count == 0) return false;
                Lend(w);
                if (rooms.Any(room => Order(w, handler, station, room, jars, d.Amount))) { Only(w, small[0].Item.ID); return true; }
                TakeBack(w);
                return false;

            case Step.NoPackaging:
                Warn(w, handler, Text.NoPackaging(w.Station.ProductSlot.Quantity, product.Name));
                return false;
        }
        return false;
    }

    private static bool Order(Watch w, Packager handler, ITransitEntity from, ITransitEntity to, ItemInstance item, int amount)
    {
        var route = new TransitRoute(from, to);
        var move = handler.MoveItemBehaviour;
        if (!move.IsTransitRouteValid(route, item, out _) || !move.CanGetToSource(route) || !move.CanGetToDestination(route))
        {
            route.Destroy();
            return false;
        }
        Orders[handler.Pointer] = (w, route, item, amount);
        return true;
    }

    public static void Start(Packager handler)
    {
        if (!Orders.Remove(handler.Pointer, out var o)) return;
        var move = handler.MoveItemBehaviour;
        if (move.Enabled || handler.IsAnyWorkInProgress())
        {
            o.Watch.Route = o.Route;
            Finish(o.Watch);
            return;
        }
        move.Initialize(o.Route, o.Item, o.Amount, false);
        move.Enable_Networked();
        handler.MarkIsWorking();
        o.Watch.Mover = handler;
        o.Watch.Route = o.Route;
        Mod.Log.Msg($"{handler.FirstName} at {handler.AssignedProperty.PropertyName}: {o.Amount} {o.Item.ID} from {o.Route.Source.Name} to {o.Route.Destination.Name}.");
    }

    private static void Warn(Watch w, Packager handler, string problem)
    {
        int today = NetworkSingleton<TimeManager>.Instance.ElapsedDays;
        if (!Mod.Notify.Value || w.WarnedDay == today) return;
        w.WarnedDay = today;
        Singleton<NotificationsManager>.Instance.SendNotification(handler.AssignedProperty.PropertyName, problem, handler.MugshotSprite, 6f, true);
    }
}
