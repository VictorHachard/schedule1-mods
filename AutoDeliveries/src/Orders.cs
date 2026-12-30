using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.Money;
using Il2CppScheduleOne.PlayerScripts;
using Il2CppScheduleOne.Property;
using Il2CppScheduleOne.UI;
using Il2CppScheduleOne.UI.Phone.Delivery;
using UnityEngine;

namespace AutoDeliveries;

internal enum State { Stocked, Off, OnTheWay, ShopClosed, NoDock, NoRoute, Unpaid, DockBusy, NoRoom, NoMoney, Refused }

/// <summary>Looks at one stock list at a time and orders through the shop's own page in the Deliveries app.</summary>
internal static class Orders
{
    // Long enough for a handler to come back or a van to leave before bothering the player.
    private const float PatienceSeconds = 90f, Forever = float.MaxValue;

    private sealed class Watch
    {
        public State State;
        public float Since;
        public bool Told;
    }

    private static readonly Dictionary<Stocks.Stock, Watch> Watches = new();
    private static int _cursor;

    public static void Reset()
    {
        Watches.Clear();
        _cursor = 0;
    }

    public static State? StateOf(Stocks.Stock stock) => Watches.TryGetValue(stock, out var w) ? w.State : null;

    public static void Tick()
    {
        var app = PlayerSingleton<DeliveryApp>.Instance;
        // The order goes through the page the player fills in: never while they have it open.
        if (app == null || app.isOpen || Stocks.All.Count == 0) return;
        _cursor = (_cursor + 1) % Stocks.All.Count;
        var stock = Stocks.All[_cursor];
        var shop = app.GetShop(stock.Shop);
        var property = Site.Find(stock.Property);
        if (shop == null || property == null) return;
        Note(stock, property, Examine(app, shop, property, stock));
    }

    private static State Examine(DeliveryApp app, DeliveryShop shop, Property property, Stocks.Stock stock)
    {
        if (!stock.Automatic) return State.Off;
        if (!IsOpenToPlayer(app, shop)) return State.ShopClosed;
        if (shop.HasActiveDelivery()) return State.OnTheWay;

        var site = new Site(property);
        shop.RefreshEntriesLocked();
        var needs = new List<Need>();
        foreach (var e in shop.listingEntries)
        {
            var item = e.MatchingListing.Item;
            if (!stock.Items.TryGetValue(item.ID, out int target) || e.LockedContainer.gameObject.activeSelf || !e.MatchingListing.IsInStock) continue;
            needs.Add(new Need(item.ID, site.HereOrComing(item.ID), target, item.StackLimit));
        }
        if (!needs.Any(n => Planner.IsLow(n.Have, n.Target))) return State.Stocked;

        if (property.LoadingDockCount == 0) return State.NoDock;
        var docks = site.FreeDocks();
        if (!site.HasRoute) return State.NoRoute;
        if (!site.HasWorker) return State.Unpaid;
        if (docks.Count == 0) return State.DockBusy;

        int van = shop.MatchingShop.DeliveryVehicle.Vehicle.Storage.ItemSlots.Count;
        foreach (var (dock, routes) in docks)
        {
            var order = Planner.Order(needs, routes, van);
            if (order.Count > 0) return Submit(shop, property, dock, order);
        }
        return State.NoRoom;
    }

    public static bool IsOpenToPlayer(DeliveryApp app, DeliveryShop shop)
    {
        foreach (var e in app._shopElements)
            if (e.Shop == shop) return e.Button.gameObject.activeSelf;
        return false;
    }

    private static State Submit(DeliveryShop shop, Property property, int dock, Dictionary<string, int> order)
    {
        // What the player left on the page is put back afterwards.
        var (destination, dockChoice) = (shop.destinationProperty, shop.loadingDockIndex);
        var cart = new List<int>();
        foreach (var e in shop.listingEntries) cart.Add(e.SelectedQuantity);
        try
        {
            foreach (var e in shop.listingEntries)
                e.SetQuantity(order.TryGetValue(e.MatchingListing.Item.ID, out int n) ? n : 0, true);
            shop.destinationProperty = property;
            shop.loadingDockIndex = dock + 1; // 0 is "none chosen"

            float cost = shop.GetCartCost() + shop.GetDeliveryFee();
            if (NetworkSingleton<MoneyManager>.Instance.onlineBalance - cost < Mod.KeepInBank.Value) return State.NoMoney;
            if (!shop.CanOrder(out string reason))
            {
                Mod.Log.Msg($"{shop.MatchingShopInterfaceCode} to {property.PropertyCode}: refused by the game ({reason}).");
                return State.Refused;
            }
            shop.SubmitOrder("");
            string items = string.Join(", ", order.Select(o => $"{o.Value} {o.Key}"));
            Mod.Log.Msg($"Ordered from {shop.MatchingShopInterfaceCode} to {property.PropertyCode}: {items} for ${cost:N0}.");
            Tell(Text.Ordered(cost), property.PropertyName);
            return State.OnTheWay;
        }
        finally
        {
            for (int i = 0; i < cart.Count; i++) shop.listingEntries[i].SetQuantity(cart[i], true);
            shop.destinationProperty = destination;
            shop.loadingDockIndex = dockChoice;
        }
    }

    private static void Note(Stocks.Stock stock, Property property, State state)
    {
        if (!Watches.TryGetValue(stock, out var w)) Watches[stock] = w = new Watch { State = State.Stocked, Since = Time.time };
        if (w.State != state)
        {
            w.State = state;
            w.Since = Time.time;
            w.Told = false;
        }
        float patience = state is State.NoRoute or State.Unpaid or State.NoRoom or State.NoMoney or State.NoDock ? PatienceSeconds : Forever;
        if (w.Told || Time.time - w.Since < patience) return;
        w.Told = true;
        Tell(property.PropertyName, Text.Problem(state));
    }

    private static void Tell(string title, string text)
    {
        if (!Mod.Notify.Value) return;
        Singleton<NotificationsManager>.Instance.SendNotification(title, text, PlayerSingleton<DeliveryApp>.Instance.AppIcon, 6f, true);
    }
}
