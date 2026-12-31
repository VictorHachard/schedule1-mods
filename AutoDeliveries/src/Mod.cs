using Il2CppFishNet;
using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.Persistence;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(AutoDeliveries.Mod), "Auto Deliveries", AutoDeliveries.Mod.Version, "Victor Hachard")]
[assembly: MelonGame("TVGS", "Schedule I")]

namespace AutoDeliveries;

public sealed class Mod : MelonMod
{
    public const string Version = "1.2.1";

    // One stock list per second is plenty: a delivery takes an hour of game time or more.
    private const float OrderSeconds = 1f, PageSeconds = 0.1f;

    internal static MelonLogger.Instance Log = null!;
    internal static MelonPreferences_Entry<int> KeepInBank = null!;
    internal static MelonPreferences_Entry<bool> Notify = null!;

    private static readonly HashSet<string> Reported = new();
    private static bool _inGame;
    private float _nextOrder, _nextPage;

    internal static bool IsHostInGame =>
        _inGame && InstanceFinder.IsServer && Singleton<LoadManager>.InstanceExists && Singleton<LoadManager>.Instance.IsGameLoaded;

    public override void OnInitializeMelon()
    {
        Log = LoggerInstance;
        var c = MelonPreferences.CreateCategory("AutoDeliveries", "Auto Deliveries");
        KeepInBank = c.CreateEntry("KeepInBank", 5000, "Keep in the bank", "Automatic orders never take the bank balance below this amount.");
        Notify = c.CreateEntry("Notifications", true, "Notifications", "When an order goes out, or when something prevents it.");
        Log.Msg($"Ready (game {Application.version}).");
    }

    public override void OnSceneWasInitialized(int buildIndex, string sceneName)
    {
        _inGame = sceneName == "Main";
        Orders.Reset();
        Stocks.Reset();
        Site.Reset();
        StockPage.Reset();
        Reported.Clear();
    }

    public override void OnUpdate()
    {
        if (!_inGame) return;
        float now = Time.time;
        if (now >= _nextPage)
        {
            _nextPage = now + PageSeconds;
            Guard("page", StockPage.Tick);
        }
        if (now >= _nextOrder)
        {
            _nextOrder = now + OrderSeconds;
            Guard("orders", () =>
            {
                if (!IsHostInGame) return;
                Stocks.EnsureLoaded();
                Orders.Tick();
            });
        }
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
