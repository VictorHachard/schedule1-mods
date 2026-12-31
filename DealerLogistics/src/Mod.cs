using Il2CppFishNet;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(DealerLogistics.Mod), "Dealer Logistics", DealerLogistics.Mod.Version, "Victor Hachard")]
[assembly: MelonGame("TVGS", "Schedule I")]

namespace DealerLogistics;

public sealed class Mod : MelonMod
{
    public const string Version = "1.4.1";

    // One small step at a time: each tick looks at one dealer and one property, never at everything.
    private const float TickSeconds = 0.2f;

    internal static MelonLogger.Instance Log = null!;
    internal static MelonPreferences_Entry<int> MinCash = null!, RestockBelow = null!, TopUpBelow = null!, MaxTrips = null!, InventorySlots = null!, MaxCustomers = null!;
    internal static MelonPreferences_Entry<float> TripSpeed = null!;
    internal static MelonPreferences_Entry<bool> Automatic = null!, Notify = null!;

    private static readonly HashSet<string> Reported = new();
    private bool _inGame;
    private float _next;

    public override void OnInitializeMelon()
    {
        Log = LoggerInstance;
        var c = MelonPreferences.CreateCategory("DealerLogistics", "Dealer Logistics");
        Automatic = c.CreateEntry("Automatic", true, "Automatic trips", "Dealers go on their own. Off: only when you ask them.");
        MinCash = c.CreateEntry("MinCash", 500, "Cash before a drop-off", "A dealer heads to a safe from this amount, unless the safe has its own on the clipboard.");
        RestockBelow = c.CreateEntry("RestockBelow", 5, "Restock below", "A dealer restocks when carrying fewer packaged units than this.");
        TopUpBelow = c.CreateEntry("TopUpBelow", 30, "Top up below", "On a trip to the safe, a dealer also takes product from the same property when carrying fewer packaged units than this.");
        MaxTrips = c.CreateEntry("MaxTrips", 3, "Dealers out at once", "Limits how many dealers are on a trip at the same time.");
        TripSpeed = c.CreateEntry("TripSpeed", 2f, "Walking speed on trips", "1 is the normal pace, which can take hours of game time across town.");
        InventorySlots = c.CreateEntry("InventorySlots", 10, "Dealer inventory slots", "The game gives 5. Takes effect when a save is loaded.");
        MaxCustomers = c.CreateEntry("MaxCustomers", 0, "Customers per dealer", "0: as many as people in the dealer's district, 10 to 14. Otherwise the same number for all.");
        Notify = c.CreateEntry("Notifications", true, "Problem notifications", "At most one a day per dealer and problem.");
        Log.Msg($"Ready (game {Application.version}).");
    }

    public override void OnSceneWasInitialized(int buildIndex, string sceneName)
    {
        _inGame = sceneName == "Main";
        Dispatcher.Reset();
        Storages.Reset();
        Assignments.Reset();
        Districts.Reset();
        Reported.Clear();
    }

    public override void OnUpdate()
    {
        if (!_inGame || Time.time < _next) return;
        _next = Time.time + TickSeconds;
        Guard("dispatch", () =>
        {
            // Storage and NPCs belong to the host in multiplayer.
            if (!InstanceFinder.IsServer || !Dispatcher.GameReady) return;
            Assignments.EnsureLoaded();
            Storages.ScanNextProperty();
            Dispatcher.Tick();
            Districts.Tick();
        });
        Guard("dealer app", DealerApp.Tick);
        Guard("vault menu", VaultMenu.Tick);
    }

    /// <summary>A failure is logged once per place and never reaches the game.</summary>
    internal static void Guard(string where, Action action)
    {
        try { action(); }
        catch (Exception e)
        {
            if (Reported.Add(where + e.GetType().Name)) Log.Error($"[{where}] {e}");
        }
    }
}
