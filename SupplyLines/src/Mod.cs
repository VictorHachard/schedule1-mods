using Il2CppFishNet;
using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.Persistence;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(SupplyLines.Mod), "Supply Lines", SupplyLines.Mod.Version, "Victor Hachard")]
[assembly: MelonGame("TVGS", "Schedule I")]

namespace SupplyLines;

public sealed class Mod : MelonMod
{
    public const string Version = "1.0.2";

    internal static MelonLogger.Instance Log = null!;
    internal static MelonPreferences_Entry<int> Small = null!, Medium = null!, Large = null!;

    private static readonly HashSet<string> Reported = new();
    private static bool _inGame;

    internal static bool IsHostInGame =>
        _inGame && InstanceFinder.IsServer && Singleton<LoadManager>.InstanceExists && Singleton<LoadManager>.Instance.IsGameLoaded;

    public override void OnInitializeMelon()
    {
        Log = LoggerInstance;
        var c = MelonPreferences.CreateCategory("SupplyLines", "Supply Lines");
        Small = c.CreateEntry("SmallPlace", 10, "Routes in a small place", "Up to 5 employees.");
        Medium = c.CreateEntry("MediumPlace", 25, "Routes in a medium place", "6 to 10 employees.");
        Large = c.CreateEntry("LargePlace", 50, "Routes in a large place", "More than 10 employees.");
        Log.Msg($"Ready (game {Application.version}).");
    }

    public override void OnSceneWasInitialized(int buildIndex, string sceneName)
    {
        _inGame = sceneName == "Main";
        Places.Reset();
        RoutesPage.Reset();
        Reported.Clear();
    }

    public override void OnUpdate()
    {
        if (!_inGame) return;
        Guard("routes", () =>
        {
            if (!IsHostInGame) return;
            Places.EnsureLoaded();
            Places.Tick();
        });
        Guard("page", RoutesPage.Tick);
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
