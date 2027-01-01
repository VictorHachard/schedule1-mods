using Il2CppFishNet;
using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.Economy;
using Il2CppScheduleOne.GameTime;
using Il2CppScheduleOne.ItemFramework;
using Il2CppScheduleOne.Persistence;
using Il2CppScheduleOne.Product;
using Il2CppScheduleOne.Quests;
using Il2CppScheduleOne.UI;
using UnityEngine;

namespace DealerLogistics;

/// <summary>Decides who goes where, and moves cash and product once they are there.</summary>
internal static class Dispatcher
{
    private sealed class Record
    {
        public Dealer Dealer = null!;
        public Trip? Trip;
        public bool WantsDeposit, WantsRestock; // asked by the player, or left over from a trip cut short
        public float NotBefore;
        public float NextLook; // for a single product running out
        public int CashWarnedDay = -1, StockWarnedDay = -1;
    }

    private const float RetrySeconds = 20f, LookSeconds = 10f;
    /// <summary>Not worth crossing town for less, in units, unless the dealer has nothing left.</summary>
    private const int MinPickup = 10;
    private static readonly Dictionary<string, Record> Records = new();
    private static int _cursor;

    public static bool GameReady =>
        Singleton<LoadManager>.InstanceExists && Singleton<LoadManager>.Instance.IsGameLoaded;

    public static void Reset()
    {
        Records.Clear();
        _cursor = 0;
    }

    public static void Tick()
    {
        foreach (var r in Records.Values)
            if (r.Trip != null) Advance(r);

        var dealers = Dealer.AllPlayerDealers;
        if (dealers == null || dealers.Count == 0) return;
        _cursor = (_cursor + 1) % dealers.Count;
        var dealer = dealers[_cursor];
        if (dealer == null || !dealer.IsRecruited) return;
        var record = RecordOf(dealer);
        if (record.Trip == null && Storages.Ready) Consider(record);
    }

    private static Record RecordOf(Dealer dealer)
    {
        if (Records.TryGetValue(dealer.ID, out var r) && r.Dealer == dealer) return r;
        r = new Record { Dealer = dealer };
        Records[dealer.ID] = r;
        Conversation.AddChoice(dealer);
        // Back from the reserve, where the extra pockets are saved.
        if (InstanceFinder.IsServer) dealer.TryMoveOverflowItems();
        return r;
    }

    private static void Consider(Record r)
    {
        var d = r.Dealer;
        if (Time.time < r.NotBefore || !Trip.CanLeave(d)) return;

        bool auto = Mod.Automatic.Value;
        int units = d.GetPackagedProductAmount();
        bool low = auto && Rules.NeedsStock(units, Mod.RestockBelow.Value);
        bool restock = r.WantsRestock || low;
        Store? stock = null;
        if (restock) stock = FindStock(d, d.transform.position, r.WantsRestock || units == 0 ? 1 : MinPickup);
        else if (auto && Time.time >= r.NextLook)
        {
            // Plenty of one product doesn't help the customers who want another.
            r.NextLook = Time.time + LookSeconds;
            stock = FindStock(d, d.transform.position, MinPickup, Mod.RestockBelow.Value);
        }
        var vault = d.Cash >= 1f && (r.WantsDeposit || auto)
            ? Storages.NearestVault(d.transform.position, d.ID, r.WantsDeposit ? float.MaxValue : d.Cash) : null;
        bool noVault = vault == null && d.Cash >= 1f && (r.WantsDeposit || auto && d.Cash >= Mod.MinCash.Value)
            && Storages.NearestVault(d.transform.position, d.ID) == null;
        if (vault == null && !noVault && !restock && stock == null) return;

        // Already going to a property: top up from its shelf on the same trip, unless they still have plenty.
        if (stock == null && vault != null && Rules.NeedsStock(units, Mod.TopUpBelow.Value))
        {
            var here = FindStock(d, vault.Entrance);
            if (here != null && here.Property == vault.Property) stock = here;
        }

        if (noVault) Warn(r, ref r.CashWarnedDay, Text.NeedVault);
        if (restock && stock == null && units == 0) Warn(r, ref r.StockWarnedDay, Text.NeedStock);

        r.WantsDeposit = r.WantsRestock = false;
        r.NotBefore = Time.time + RetrySeconds;
        if (vault == null && stock == null) return;
        r.Trip = new Trip(d, vault, stock);
    }

    private static void Advance(Record r)
    {
        var trip = r.Trip!;
        bool running;
        try { running = trip.Step(); }
        catch
        {
            // Whatever went wrong, the dealer goes back to their normal life.
            r.Trip = null;
            trip.Release();
            throw;
        }
        if (running) return;
        r.Trip = null;
        r.NotBefore = Time.time + RetrySeconds;
        // An order cut short by a deal is taken up again afterwards.
        if (trip.Interrupted) Mod.Log.Msg($"{r.Dealer.FirstName}: trip cut short with ${r.Dealer.Cash:N0} on them, goes again when free.");
        if (trip.Interrupted && trip.Vault != null) r.WantsDeposit = true;
        if (trip.Interrupted && trip.Stock != null) r.WantsRestock = true;
    }

    /// <summary>
    /// True while the dealer should finish their trip before leaving for a deal: none of their deals is at risk.
    /// </summary>
    public static bool HoldsDeals(Dealer d)
    {
        if (!Records.TryGetValue(d.ID, out var r) || r.Trip == null || r.Dealer != d) return false;
        int now = NetworkSingleton<TimeManager>.Instance.CurrentTime;
        var left = new List<int>();
        foreach (var c in d.ActiveContracts)
        {
            if (c == null) continue;
            int minutes = int.MaxValue;
            // The game itself stops waiting for the right time of day four hours before the end.
            if (c.Expires) minutes = c.GetMinsUntilExpiry() - 240;
            var window = c.DeliveryWindow;
            if (window != null && window.IsEnabled) minutes = Math.Min(minutes, Rules.MinutesUntil(now, window.WindowEndTime));
            left.Add(minutes - WalkMinutes(d, r.Trip, c));
        }
        return Rules.DealsCanWait(left);
    }

    /// <summary>The game's own estimate of the walk to a deal, from here or from where the trip leads, whichever is further.</summary>
    private static int WalkMinutes(Dealer d, Trip trip, Contract c)
    {
        var place = c.DeliveryLocation?.CustomerStandPoint;
        if (place == null) return 0;
        float metres = Vector3.Distance(d.transform.position, place.position);
        foreach (var store in new[] { trip.Vault, trip.Stock })
            if (store is { Alive: true }) metres = Math.Max(metres, Vector3.Distance(store.Entrance, place.position));
        return (int)Math.Min(metres * 1.5f / Math.Max(d.Movement.SpeedController.DefaultSpeed, 0.1f), 360f);
    }

    // ---- the two jobs ----

    /// <summary>The nearest shelf that still has something for this dealer once shared.</summary>
    /// <param name="least">Units it must have for them.</param>
    /// <param name="shortBelow">Only count the products they carry fewer units of than this.</param>
    public static Store? FindStock(Dealer d, Vector3 from, int least = 1, int? shortBelow = null)
    {
        var carried = new Dictionary<string, int>();
        if (shortBelow != null)
            foreach (var s in d.GetAllSlots())
                if (Storages.IsSellable(s)) carried[s.ItemInstance.ID] = carried.GetValueOrDefault(s.ItemInstance.ID) + s.Quantity * UnitsIn(s.ItemInstance);
        return Storages.NearestStock(from, d.ID, store =>
        {
            var shares = Shares(d, store);
            int units = 0;
            foreach (var s in store.Slots)
            {
                if (!Storages.IsSellable(s) || shortBelow is { } limit && carried.GetValueOrDefault(s.ItemInstance.ID) >= limit) continue;
                string key = KeyOf(s.ItemInstance);
                int n = Math.Min(Math.Min(s.Quantity, shares[key]), d.Inventory.GetCapacityForItem(s.ItemInstance));
                if (n <= 0) continue;
                shares[key] -= n;
                units += n * UnitsIn(s.ItemInstance);
                if (units >= least) return true;
            }
            return false;
        });
    }

    // 1 for a baggie, 5 for a jar, 20 for a brick.
    private static int UnitsIn(ItemInstance item) => item.Cast<ProductItemInstance>().Amount;

    /// <summary>What a dealer may take of each product, so that the first one there doesn't empty the shelf.</summary>
    private static Dictionary<string, int> Shares(Dealer d, Store store)
    {
        var stock = Packaged(store.Slots);
        var others = new List<Dictionary<string, int>>();
        foreach (var o in Dealer.AllPlayerDealers)
            if (o != null && o.IsRecruited && o.ID != d.ID && store.Access.Allows(o.ID)) others.Add(Packaged(o.GetAllSlots()));
        var own = Packaged(d.GetAllSlots());
        return stock.ToDictionary(p => p.Key, p =>
            Rules.FairShare(p.Value, own.GetValueOrDefault(p.Key), others.Select(o => o.GetValueOrDefault(p.Key))));
    }

    private static Dictionary<string, int> Packaged(Il2CppSystem.Collections.Generic.List<ItemSlot> slots)
    {
        var count = new Dictionary<string, int>();
        foreach (var s in slots)
        {
            if (!Storages.IsSellable(s)) continue;
            string key = KeyOf(s.ItemInstance);
            count[key] = count.GetValueOrDefault(key) + s.Quantity;
        }
        return count;
    }

    // A jar and a baggie of the same product are shared separately.
    private static string KeyOf(ItemInstance item) => item.ID + "/" + item.Cast<ProductItemInstance>().PackagingID;

    public static void Deposit(Dealer d, Store vault)
    {
        float cash = d.Cash;
        if (cash < 1f || !vault.Alive) return;
        // The dealer is only charged once the cash is in the safe.
        if (!Storages.AddCash(vault.Slots, cash)) return;
        d.ChangeCash(-cash);
        Mod.Log.Msg($"{d.FirstName}: ${cash:N0} stored at {vault.Place}.");
    }

    public static void Restock(Dealer d, Store stock)
    {
        if (!stock.Alive) return;
        var slots = new List<ItemSlot>();
        foreach (var s in stock.Slots) if (Storages.IsSellable(s)) slots.Add(s);
        var carried = new HashSet<string>();
        foreach (var s in d.Inventory.ItemSlots) if (s.ItemInstance != null) carried.Add(s.ItemInstance.ID);

        var shares = Shares(d, stock);
        int taken = 0;
        foreach (int i in Rules.PickOrder(slots.Select(s => s.ItemInstance.ID).ToList(), carried))
        {
            var slot = slots[i];
            string key = KeyOf(slot.ItemInstance);
            int n = Math.Min(Math.Min(slot.Quantity, shares[key]), d.Inventory.GetCapacityForItem(slot.ItemInstance));
            if (n <= 0) continue;
            var copy = slot.ItemInstance.GetCopy(n);
            slot.ChangeQuantity(-n);
            d.Inventory.InsertItem(copy);
            shares[key] -= n;
            taken += n;
        }
        if (taken > 0) Mod.Log.Msg($"{d.FirstName}: took {taken} units at {stock.Place}.");
    }

    // ---- the player's side ----

    public static string Order(Dealer d)
    {
        var r = RecordOf(d);
        Storages.ScanAll();
        if (!Storages.AnyFor(d.ID)) return Text.NeedSetup;
        var from = d.transform.position;
        r.WantsDeposit = d.Cash >= 1f && Storages.NearestVault(from, d.ID) != null;
        r.WantsRestock = FindStock(d, from) != null;
        if (r.Trip != null) return Text.OnMyWay;
        if (!r.WantsDeposit && !r.WantsRestock) return Text.NothingToDo;
        r.NotBefore = 0f;
        return Trip.OnDeal(d) ? Text.AfterDeal : Text.OnMyWay;
    }

    public static string StatusOf(Dealer d)
    {
        Records.TryGetValue(d.ID, out var r);
        if (r?.Trip != null) return r.Trip.Status;
        if (Trip.OnDeal(d)) return r != null && (r.WantsDeposit || r.WantsRestock) ? Text.Waiting : Text.Dealing;
        return Text.Idle;
    }

    private static void Warn(Record r, ref int day, string problem)
    {
        int today = NetworkSingleton<TimeManager>.Instance.ElapsedDays;
        if (!Mod.Notify.Value || day == today) return;
        day = today;
        Singleton<NotificationsManager>.Instance.SendNotification(r.Dealer.FirstName, problem, r.Dealer.MugshotSprite, 6f, true);
    }
}
